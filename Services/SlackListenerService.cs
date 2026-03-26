using System.Text.RegularExpressions;
using SlackNet;
using SlackNet.Events;
using SlackNet.WebApi;
using SlackServer.Models;
using YamlDotNet.Serialization;
using YamlDotNet.Serialization.NamingConventions;

namespace SlackServer.Services;

public class SlackListenerService(
    ILogger<SlackListenerService> logger,
    ILoggerFactory loggerFactory) : BackgroundService
{
    private SlackServiceBuilder? _slackServiceBuilder;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var configPath = Path.Combine(AppContext.BaseDirectory, "config.yaml");
        if (!System.IO.File.Exists(configPath))
        {
            logger.LogError("config.yaml not found at {Path}", configPath);
            return;
        }

        var yaml = await System.IO.File.ReadAllTextAsync(configPath, stoppingToken);
        var deserializer = new DeserializerBuilder()
            .WithNamingConvention(CamelCaseNamingConvention.Instance)
            .Build();
        var config = deserializer.Deserialize<SlackServerConfig>(yaml);

        if (string.IsNullOrEmpty(config.Slack.AppToken) || string.IsNullOrEmpty(config.Slack.BotToken))
        {
            logger.LogError("Slack appToken and botToken must be configured in config.yaml");
            return;
        }

        logger.LogInformation("Loaded {Count} bot(s) from config.yaml", config.Bots.Count);
        foreach (var bot in config.Bots)
        {
            logger.LogInformation("  - {Name}: {Type} | {Pattern} | {Script}",
                bot.Name, bot.Type, bot.MessagePattern, bot.Script);
        }

        ISlackApiClient? apiClient = null;
        _slackServiceBuilder = new SlackServiceBuilder()
            .UseApiToken(config.Slack.BotToken)
            .UseAppLevelToken(config.Slack.AppToken)
            .RegisterEventHandler(_ => new MessageHandler(
                config, () => apiClient!, loggerFactory, logger));

        apiClient = _slackServiceBuilder.GetApiClient();
        var socketModeClient = _slackServiceBuilder.GetSocketModeClient();

        logger.LogInformation("Connecting to Slack via Socket Mode...");
        await socketModeClient.Connect();
        logger.LogInformation("✅ Connected to Slack! Ready to process bot commands.");

        try
        {
            await Task.Delay(Timeout.Infinite, stoppingToken);
        }
        catch (OperationCanceledException)
        {
            logger.LogInformation("SlackServer is shutting down...");
        }
    }

    public override async Task StopAsync(CancellationToken cancellationToken)
    {
        if (_slackServiceBuilder is IDisposable disposable)
            disposable.Dispose();

        await base.StopAsync(cancellationToken);
    }
}

file class MessageHandler(
    SlackServerConfig config,
    Func<ISlackApiClient> getApi,
    ILoggerFactory loggerFactory,
    Microsoft.Extensions.Logging.ILogger logger) : IEventHandler<MessageEvent>
{
    public async Task Handle(MessageEvent slackEvent)
    {
        // Ignore bot messages to avoid loops
        if (!string.IsNullOrEmpty(slackEvent.BotId))
            return;

        var text = slackEvent.Text ?? "";
        var channel = slackEvent.Channel ?? "";
        var channelType = slackEvent.ChannelType ?? "";
        var ts = slackEvent.Ts ?? "";
        var userId = slackEvent.User ?? "";

        logger.LogDebug("Message in {Channel} (type={ChannelType}) from {User}: {Text}",
            channel, channelType, userId, text);

        // Get user info for username
        string userName = userId;
        try
        {
            var userInfo = await getApi().Users.Info(userId);
            userName = userInfo?.Name ?? userInfo?.RealName ?? userId;
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Failed to get user info for {UserId}", userId);
        }

        // Find matching bots
        var matchingBots = config.Bots.Where(bot => IsMatch(bot, channel, channelType, text)).ToList();

        if (matchingBots.Count == 0)
        {
            logger.LogDebug("No bots matched the message");
            return;
        }

        // Execute each matching bot
        foreach (var bot in matchingBots)
        {
            logger.LogInformation("Bot '{Name}' matched message in {Channel}", bot.Name, channel);

            try
            {
                await ExecuteBotAsync(bot, text, channel, ts, userId, userName);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error executing bot '{Name}'", bot.Name);

                // Post error message to thread
                try
                {
                    await getApi().Chat.PostMessage(new Message
                    {
                        Channel = channel,
                        ThreadTs = ts,
                        Text = $"❌ Bot '{bot.Name}' encountered an error: {ex.Message}"
                    });
                }
                catch (Exception postEx)
                {
                    logger.LogError(postEx, "Failed to post error message for bot '{Name}'", bot.Name);
                }
            }
        }
    }

    private async Task ExecuteBotAsync(
        BotDefinition bot,
        string messageText,
        string channel,
        string timestamp,
        string userId,
        string userName)
    {
        // Create message reference store for this bot execution
        var referenceStore = new MessageReferenceStore();

        // Create action processor
        var actionProcessor = new ActionProcessor(
            getApi(),
            referenceStore,
            loggerFactory.CreateLogger<ActionProcessor>());

        // Create bot executor
        var botExecutor = new BotExecutor(
            actionProcessor,
            loggerFactory.CreateLogger<BotExecutor>());

        // Execute the bot
        var result = await botExecutor.ExecuteAsync(
            bot,
            messageText,
            channel,
            timestamp,
            userId,
            userName);

        // Log summary
        if (result.TimedOut)
        {
            logger.LogWarning("Bot '{Name}' timed out after {Elapsed}s", bot.Name, result.Elapsed.TotalSeconds);
        }
        else if (result.ExitCode != 0)
        {
            logger.LogWarning("Bot '{Name}' exited with code {ExitCode}", bot.Name, result.ExitCode);
        }
        else
        {
            logger.LogInformation("Bot '{Name}' completed successfully: {Actions} actions in {Elapsed}s",
                bot.Name, result.ActionsProcessed, result.Elapsed.TotalSeconds);
        }

        // Log stderr if any
        if (result.StderrLines.Count > 0)
        {
            logger.LogDebug("Bot '{Name}' stderr output: {Lines}",
                bot.Name, string.Join("\n", result.StderrLines));
        }
    }

    private static bool IsMatch(BotDefinition bot, string channel, string channelType, string text)
    {
        var isDm = channelType == "im";

        // Check bot type
        if (bot.Type == "bot_dm" && !isDm)
            return false;

        if (bot.Type == "channel")
        {
            if (isDm) return false;
            if (bot.ChannelId != null && !string.Equals(bot.ChannelId, channel, StringComparison.OrdinalIgnoreCase))
                return false;
        }

        // Type "all" matches both channels and DMs

        // Check message pattern
        try
        {
            return Regex.IsMatch(text, bot.MessagePattern, RegexOptions.IgnoreCase, TimeSpan.FromSeconds(1));
        }
        catch (RegexMatchTimeoutException)
        {
            return false;
        }
    }
}
