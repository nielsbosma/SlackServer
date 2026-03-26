using System.Text.Json.Serialization;

namespace SlackServer.Models;

/// <summary>
/// Base class for all bot actions
/// </summary>
public abstract class BotAction
{
    [JsonPropertyName("action")]
    public string Action { get; set; } = "";
}

/// <summary>
/// Post a simple text message
/// </summary>
public class PostMessageAction : BotAction
{
    [JsonPropertyName("channel")]
    public string Channel { get; set; } = "";

    [JsonPropertyName("text")]
    public string Text { get; set; } = "";

    [JsonPropertyName("thread_ts")]
    public string? ThreadTs { get; set; }

    [JsonPropertyName("store_as")]
    public string? StoreAs { get; set; }
}

/// <summary>
/// Update a previously posted message
/// </summary>
public class UpdateMessageAction : BotAction
{
    [JsonPropertyName("channel")]
    public string Channel { get; set; } = "";

    [JsonPropertyName("message_ref")]
    public string MessageRef { get; set; } = "";

    [JsonPropertyName("text")]
    public string Text { get; set; } = "";
}

/// <summary>
/// Delete a message
/// </summary>
public class DeleteMessageAction : BotAction
{
    [JsonPropertyName("channel")]
    public string Channel { get; set; } = "";

    [JsonPropertyName("message_ref")]
    public string? MessageRef { get; set; }

    [JsonPropertyName("timestamp")]
    public string? Timestamp { get; set; }
}

/// <summary>
/// Add an emoji reaction to a message
/// </summary>
public class AddReactionAction : BotAction
{
    [JsonPropertyName("channel")]
    public string Channel { get; set; } = "";

    [JsonPropertyName("timestamp")]
    public string Timestamp { get; set; } = "";

    [JsonPropertyName("emoji")]
    public string Emoji { get; set; } = "";
}

/// <summary>
/// Remove an emoji reaction from a message
/// </summary>
public class RemoveReactionAction : BotAction
{
    [JsonPropertyName("channel")]
    public string Channel { get; set; } = "";

    [JsonPropertyName("timestamp")]
    public string Timestamp { get; set; } = "";

    [JsonPropertyName("emoji")]
    public string Emoji { get; set; } = "";
}

/// <summary>
/// Post a message with Block Kit blocks
/// </summary>
public class PostBlocksAction : BotAction
{
    [JsonPropertyName("channel")]
    public string Channel { get; set; } = "";

    [JsonPropertyName("text")]
    public string Text { get; set; } = "";

    [JsonPropertyName("blocks")]
    public object[]? Blocks { get; set; }

    [JsonPropertyName("thread_ts")]
    public string? ThreadTs { get; set; }

    [JsonPropertyName("store_as")]
    public string? StoreAs { get; set; }
}

/// <summary>
/// Update a message with new blocks
/// </summary>
public class UpdateBlocksAction : BotAction
{
    [JsonPropertyName("channel")]
    public string Channel { get; set; } = "";

    [JsonPropertyName("message_ref")]
    public string MessageRef { get; set; } = "";

    [JsonPropertyName("text")]
    public string Text { get; set; } = "";

    [JsonPropertyName("blocks")]
    public object[]? Blocks { get; set; }
}

/// <summary>
/// Post an ephemeral message (only visible to specified user)
/// </summary>
public class PostEphemeralAction : BotAction
{
    [JsonPropertyName("channel")]
    public string Channel { get; set; } = "";

    [JsonPropertyName("user")]
    public string User { get; set; } = "";

    [JsonPropertyName("text")]
    public string Text { get; set; } = "";

    [JsonPropertyName("blocks")]
    public object[]? Blocks { get; set; }
}

/// <summary>
/// Upload a file to Slack
/// </summary>
public class UploadFileAction : BotAction
{
    [JsonPropertyName("channel")]
    public string Channel { get; set; } = "";

    [JsonPropertyName("content")]
    public string Content { get; set; } = "";

    [JsonPropertyName("filename")]
    public string Filename { get; set; } = "";

    [JsonPropertyName("title")]
    public string? Title { get; set; }

    [JsonPropertyName("initial_comment")]
    public string? InitialComment { get; set; }

    [JsonPropertyName("thread_ts")]
    public string? ThreadTs { get; set; }
}

/// <summary>
/// Log a message (for debugging, not sent to Slack)
/// </summary>
public class LogAction : BotAction
{
    [JsonPropertyName("level")]
    public string Level { get; set; } = "info";

    [JsonPropertyName("message")]
    public string Message { get; set; } = "";
}
