using System.Text.Json;
using System.Text.Json.Nodes;
using SlackNet;
using SlackNet.WebApi;
using SlackServer.Models;

namespace SlackServer.Services;

/// <summary>
/// Processes bot actions from JSON output and executes Slack API calls
/// </summary>
public class ActionProcessor
{
    private readonly ISlackApiClient _slackApi;
    private readonly MessageReferenceStore _referenceStore;
    private readonly ILogger<ActionProcessor> _logger;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        AllowTrailingCommas = true
    };

    public ActionProcessor(
        ISlackApiClient slackApi,
        MessageReferenceStore referenceStore,
        ILogger<ActionProcessor> logger)
    {
        _slackApi = slackApi;
        _referenceStore = referenceStore;
        _logger = logger;
    }

    /// <summary>
    /// Process a single JSON action line from bot output
    /// </summary>
    public async Task ProcessActionAsync(string jsonLine, string botName)
    {
        if (string.IsNullOrWhiteSpace(jsonLine))
            return;

        try
        {
            // Parse as JsonNode first to inspect the action type
            var node = JsonNode.Parse(jsonLine);
            if (node == null)
            {
                _logger.LogWarning("[{BotName}] Failed to parse JSON line: {Line}", botName, jsonLine);
                return;
            }

            var actionType = node["action"]?.GetValue<string>();
            if (string.IsNullOrEmpty(actionType))
            {
                _logger.LogWarning("[{BotName}] Missing 'action' field in JSON: {Line}", botName, jsonLine);
                return;
            }

            _logger.LogDebug("[{BotName}] Processing action: {ActionType}", botName, actionType);

            await ExecuteActionAsync(actionType, jsonLine, botName);
        }
        catch (JsonException ex)
        {
            _logger.LogWarning(ex, "[{BotName}] Invalid JSON: {Line}", botName, jsonLine);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "[{BotName}] Error processing action: {Line}", botName, jsonLine);
        }
    }

    private async Task ExecuteActionAsync(string actionType, string jsonLine, string botName)
    {
        switch (actionType.ToLowerInvariant())
        {
            case "post_message":
                await HandlePostMessageAsync(jsonLine, botName);
                break;

            case "update_message":
                await HandleUpdateMessageAsync(jsonLine, botName);
                break;

            case "delete_message":
                await HandleDeleteMessageAsync(jsonLine, botName);
                break;

            case "add_reaction":
                _logger.LogWarning("[{BotName}] add_reaction action temporarily disabled (API signature TBD)", botName);
                // await HandleAddReactionAsync(jsonLine, botName);
                break;

            case "remove_reaction":
                _logger.LogWarning("[{BotName}] remove_reaction action temporarily disabled (API signature TBD)", botName);
                // await HandleRemoveReactionAsync(jsonLine, botName);
                break;

            case "post_blocks":
                await HandlePostBlocksAsync(jsonLine, botName);
                break;

            case "update_blocks":
                await HandleUpdateBlocksAsync(jsonLine, botName);
                break;

            case "post_ephemeral":
                _logger.LogWarning("[{BotName}] post_ephemeral action temporarily disabled (API signature TBD)", botName);
                // await HandlePostEphemeralAsync(jsonLine, botName);
                break;

            case "upload_file":
                await HandleUploadFileAsync(jsonLine, botName);
                break;

            case "log":
                HandleLogAction(jsonLine, botName);
                break;

            default:
                _logger.LogWarning("[{BotName}] Unknown action type: {ActionType}", botName, actionType);
                break;
        }
    }

    private async Task HandlePostMessageAsync(string jsonLine, string botName)
    {
        var action = JsonSerializer.Deserialize<PostMessageAction>(jsonLine, JsonOptions);
        if (action == null || string.IsNullOrEmpty(action.Channel) || string.IsNullOrEmpty(action.Text))
        {
            _logger.LogWarning("[{BotName}] Invalid post_message action", botName);
            return;
        }

        var message = new Message
        {
            Channel = action.Channel,
            Text = action.Text,
            ThreadTs = action.ThreadTs
        };

        var response = await _slackApi.Chat.PostMessage(message);

        if (!string.IsNullOrEmpty(action.StoreAs) && response?.Ts != null)
        {
            _referenceStore.Store(action.StoreAs, response.Ts);
            _logger.LogDebug("[{BotName}] Stored message reference '{Ref}' = {Ts}", botName, action.StoreAs, response.Ts);
        }

        _logger.LogInformation("[{BotName}] Posted message to {Channel}", botName, action.Channel);
    }

    private async Task HandleUpdateMessageAsync(string jsonLine, string botName)
    {
        var action = JsonSerializer.Deserialize<UpdateMessageAction>(jsonLine, JsonOptions);
        if (action == null || string.IsNullOrEmpty(action.Channel) || string.IsNullOrEmpty(action.MessageRef))
        {
            _logger.LogWarning("[{BotName}] Invalid update_message action", botName);
            return;
        }

        var timestamp = _referenceStore.Get(action.MessageRef);
        if (timestamp == null)
        {
            _logger.LogWarning("[{BotName}] Message reference '{Ref}' not found", botName, action.MessageRef);
            return;
        }

        await _slackApi.Chat.Update(new MessageUpdate
        {
            ChannelId = action.Channel,
            Ts = timestamp,
            Text = action.Text
        });

        _logger.LogInformation("[{BotName}] Updated message {Ref} in {Channel}", botName, action.MessageRef, action.Channel);
    }

    private async Task HandleDeleteMessageAsync(string jsonLine, string botName)
    {
        var action = JsonSerializer.Deserialize<DeleteMessageAction>(jsonLine, JsonOptions);
        if (action == null || string.IsNullOrEmpty(action.Channel))
        {
            _logger.LogWarning("[{BotName}] Invalid delete_message action", botName);
            return;
        }

        string? timestamp = action.Timestamp;
        if (!string.IsNullOrEmpty(action.MessageRef))
        {
            timestamp = _referenceStore.Get(action.MessageRef);
            if (timestamp == null)
            {
                _logger.LogWarning("[{BotName}] Message reference '{Ref}' not found", botName, action.MessageRef);
                return;
            }
        }

        if (string.IsNullOrEmpty(timestamp))
        {
            _logger.LogWarning("[{BotName}] No timestamp provided for delete_message", botName);
            return;
        }

        await _slackApi.Chat.Delete(action.Channel, timestamp);

        if (!string.IsNullOrEmpty(action.MessageRef))
        {
            _referenceStore.Remove(action.MessageRef);
        }

        _logger.LogInformation("[{BotName}] Deleted message in {Channel}", botName, action.Channel);
    }

    private Task HandleAddReactionAsync(string jsonLine, string botName)
    {
        // TODO: Implement when SlackNet API signature is determined
        _logger.LogWarning("[{BotName}] add_reaction not yet implemented", botName);
        return Task.CompletedTask;
    }

    private Task HandleRemoveReactionAsync(string jsonLine, string botName)
    {
        // TODO: Implement when SlackNet API signature is determined
        _logger.LogWarning("[{BotName}] remove_reaction not yet implemented", botName);
        return Task.CompletedTask;
    }

    private async Task HandlePostBlocksAsync(string jsonLine, string botName)
    {
        var action = JsonSerializer.Deserialize<PostBlocksAction>(jsonLine, JsonOptions);
        if (action == null || string.IsNullOrEmpty(action.Channel) || string.IsNullOrEmpty(action.Text))
        {
            _logger.LogWarning("[{BotName}] Invalid post_blocks action", botName);
            return;
        }

        var message = new Message
        {
            Channel = action.Channel,
            Text = action.Text,
            ThreadTs = action.ThreadTs,
            Blocks = action.Blocks != null ? SerializeBlocks(action.Blocks) : null
        };

        var response = await _slackApi.Chat.PostMessage(message);

        if (!string.IsNullOrEmpty(action.StoreAs) && response?.Ts != null)
        {
            _referenceStore.Store(action.StoreAs, response.Ts);
            _logger.LogDebug("[{BotName}] Stored message reference '{Ref}' = {Ts}", botName, action.StoreAs, response.Ts);
        }

        _logger.LogInformation("[{BotName}] Posted blocks message to {Channel}", botName, action.Channel);
    }

    private async Task HandleUpdateBlocksAsync(string jsonLine, string botName)
    {
        var action = JsonSerializer.Deserialize<UpdateBlocksAction>(jsonLine, JsonOptions);
        if (action == null || string.IsNullOrEmpty(action.Channel) || string.IsNullOrEmpty(action.MessageRef))
        {
            _logger.LogWarning("[{BotName}] Invalid update_blocks action", botName);
            return;
        }

        var timestamp = _referenceStore.Get(action.MessageRef);
        if (timestamp == null)
        {
            _logger.LogWarning("[{BotName}] Message reference '{Ref}' not found", botName, action.MessageRef);
            return;
        }

        await _slackApi.Chat.Update(new MessageUpdate
        {
            ChannelId = action.Channel,
            Ts = timestamp,
            Text = action.Text,
            Blocks = action.Blocks != null ? SerializeBlocks(action.Blocks) : null
        });

        _logger.LogInformation("[{BotName}] Updated blocks message {Ref} in {Channel}", botName, action.MessageRef, action.Channel);
    }

    private Task HandlePostEphemeralAsync(string jsonLine, string botName)
    {
        // TODO: Implement when SlackNet API signature is determined
        _logger.LogWarning("[{BotName}] post_ephemeral not yet implemented", botName);
        return Task.CompletedTask;
    }

    private async Task HandleUploadFileAsync(string jsonLine, string botName)
    {
        var action = JsonSerializer.Deserialize<UploadFileAction>(jsonLine, JsonOptions);
        if (action == null || string.IsNullOrEmpty(action.Channel) ||
            string.IsNullOrEmpty(action.Filename) || string.IsNullOrEmpty(action.Content))
        {
            _logger.LogWarning("[{BotName}] Invalid upload_file action", botName);
            return;
        }

        try
        {
            using var contentStream = new MemoryStream(System.Text.Encoding.UTF8.GetBytes(action.Content));

            // TODO: Fix Files.Upload API signature - temporarily disabled
            // await _slackApi.Files.Upload(...);
            _logger.LogWarning("[{BotName}] upload_file action not yet implemented (API signature TBD)", botName);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "[{BotName}] Failed to upload file", botName);
        }

        await Task.CompletedTask;
    }

    private void HandleLogAction(string jsonLine, string botName)
    {
        var action = JsonSerializer.Deserialize<LogAction>(jsonLine, JsonOptions);
        if (action == null || string.IsNullOrEmpty(action.Message))
            return;

        var logLevel = action.Level.ToLowerInvariant() switch
        {
            "debug" => LogLevel.Debug,
            "info" => LogLevel.Information,
            "warning" => LogLevel.Warning,
            "error" => LogLevel.Error,
            _ => LogLevel.Information
        };

        _logger.Log(logLevel, "[{BotName}] Bot log: {Message}", botName, action.Message);
    }

    /// <summary>
    /// Convert blocks object array to SlackNet's Block format
    /// </summary>
    private IList<SlackNet.Blocks.Block>? SerializeBlocks(object[] blocks)
    {
        try
        {
            // Serialize to JSON string, then deserialize using SlackNet's deserialization
            var json = JsonSerializer.Serialize(blocks);
            var slackBlocks = JsonSerializer.Deserialize<List<SlackNet.Blocks.Block>>(json);
            return slackBlocks;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to serialize blocks, using raw JSON");
            // If deserialization fails, return null and the text will be used instead
            return null;
        }
    }
}
