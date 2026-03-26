using System.Diagnostics;
using System.Text;
using SlackServer.Models;

namespace SlackServer.Services;

public record BotExecutionResult(
    int ExitCode,
    bool TimedOut,
    TimeSpan Elapsed,
    int ActionsProcessed,
    List<string> StderrLines
);

/// <summary>
/// Executes bot scripts and processes their JSON output
/// </summary>
public class BotExecutor
{
    private readonly ActionProcessor _actionProcessor;
    private readonly ILogger<BotExecutor> _logger;

    public BotExecutor(ActionProcessor actionProcessor, ILogger<BotExecutor> logger)
    {
        _actionProcessor = actionProcessor;
        _logger = logger;
    }

    /// <summary>
    /// Execute a bot script and process its actions
    /// </summary>
    public async Task<BotExecutionResult> ExecuteAsync(
        BotDefinition bot,
        string messageText,
        string channel,
        string timestamp,
        string userId,
        string userName)
    {
        _logger.LogInformation("[{BotName}] Executing: {Script}", bot.Name, bot.Script);

        var startInfo = CreateProcessStartInfo(bot, messageText, channel, timestamp, userId, userName);
        var sw = Stopwatch.StartNew();

        using var process = new Process { StartInfo = startInfo };
        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(bot.Timeout));

        var stderrLines = new List<string>();
        var actionsProcessed = 0;

        // Handle stderr asynchronously
        process.ErrorDataReceived += (sender, e) =>
        {
            if (!string.IsNullOrEmpty(e.Data))
            {
                stderrLines.Add(e.Data);
                _logger.LogDebug("[{BotName}] stderr: {Line}", bot.Name, e.Data);
            }
        };

        process.Start();
        process.BeginErrorReadLine();

        // Process stdout line by line
        var stdoutTask = Task.Run(async () =>
        {
            try
            {
                while (!process.StandardOutput.EndOfStream && !cts.Token.IsCancellationRequested)
                {
                    var line = await process.StandardOutput.ReadLineAsync(cts.Token);
                    if (!string.IsNullOrWhiteSpace(line))
                    {
                        await _actionProcessor.ProcessActionAsync(line, bot.Name);
                        actionsProcessed++;
                    }
                }
            }
            catch (OperationCanceledException)
            {
                // Timeout occurred
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "[{BotName}] Error reading stdout", bot.Name);
            }
        }, cts.Token);

        bool timedOut = false;
        try
        {
            await process.WaitForExitAsync(cts.Token);
            await stdoutTask; // Wait for stdout processing to complete
        }
        catch (OperationCanceledException)
        {
            timedOut = true;
            try
            {
                process.Kill(entireProcessTree: true);
                _logger.LogWarning("[{BotName}] Process killed due to timeout", bot.Name);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "[{BotName}] Error killing process", bot.Name);
            }
        }

        sw.Stop();

        var exitCode = timedOut ? -1 : process.ExitCode;

        _logger.LogInformation(
            "[{BotName}] Execution finished: exitCode={ExitCode}, timedOut={TimedOut}, elapsed={Elapsed}s, actions={Actions}",
            bot.Name, exitCode, timedOut, sw.Elapsed.TotalSeconds, actionsProcessed);

        return new BotExecutionResult(
            exitCode,
            timedOut,
            sw.Elapsed,
            actionsProcessed,
            stderrLines
        );
    }

    private ProcessStartInfo CreateProcessStartInfo(
        BotDefinition bot,
        string messageText,
        string channel,
        string timestamp,
        string userId,
        string userName)
    {
        // Parse script command - split on first space to get command and args
        var scriptParts = bot.Script.Split(' ', 2, StringSplitOptions.TrimEntries);
        var command = scriptParts[0];
        var arguments = scriptParts.Length > 1 ? scriptParts[1] : "";

        var startInfo = new ProcessStartInfo
        {
            FileName = command,
            Arguments = arguments,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            RedirectStandardInput = true,
            UseShellExecute = false,
            CreateNoWindow = true,
            StandardOutputEncoding = Encoding.UTF8,
            StandardErrorEncoding = Encoding.UTF8
        };

        // Set working directory
        if (!string.IsNullOrEmpty(bot.WorkingDirectory))
        {
            startInfo.WorkingDirectory = bot.WorkingDirectory;
        }

        // Set standard environment variables
        startInfo.Environment["TRIGGER_MESSAGE"] = messageText;
        startInfo.Environment["TRIGGER_CHANNEL"] = channel;
        startInfo.Environment["TRIGGER_TS"] = timestamp;
        startInfo.Environment["TRIGGER_USER"] = userId;
        startInfo.Environment["TRIGGER_USER_NAME"] = userName;
        startInfo.Environment["BOT_NAME"] = bot.Name;

        // Set custom environment variables from bot config
        if (bot.Environment != null)
        {
            foreach (var (key, value) in bot.Environment)
            {
                // Support environment variable expansion like ${VAR_NAME}
                var expandedValue = Environment.ExpandEnvironmentVariables(value);
                startInfo.Environment[key] = expandedValue;
            }
        }

        return startInfo;
    }
}
