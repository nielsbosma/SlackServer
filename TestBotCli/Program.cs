using System.Text.Json;
using System.Text.Json.Serialization;

// Test bot that demonstrates various Slack response types via JSON protocol

var message = Environment.GetEnvironmentVariable("TRIGGER_MESSAGE") ?? "";
var channel = Environment.GetEnvironmentVariable("TRIGGER_CHANNEL") ?? "";
var timestamp = Environment.GetEnvironmentVariable("TRIGGER_TS") ?? "";
var user = Environment.GetEnvironmentVariable("TRIGGER_USER") ?? "";

var options = new JsonSerializerOptions
{
    PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
    DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
};

void SendAction(object action)
{
    var json = JsonSerializer.Serialize(action, options);
    Console.WriteLine(json);
}

// Example 1: Simple text message
SendAction(new
{
    Action = "post_message",
    Channel = channel,
    Text = "🤖 C# Test Bot activated!"
});

await Task.Delay(500);

// Example 2: Add reaction
SendAction(new
{
    Action = "add_reaction",
    Channel = channel,
    Timestamp = timestamp,
    Emoji = "robot_face"
});

await Task.Delay(500);

// Example 3: Thread reply
SendAction(new
{
    Action = "post_message",
    Channel = channel,
    ThreadTs = timestamp,
    Text = $"Analyzing your message: `{message}`"
});

await Task.Delay(800);

// Example 4: Rich blocks with code snippet
SendAction(new
{
    Action = "post_blocks",
    Channel = channel,
    ThreadTs = timestamp,
    Blocks = new object[]
    {
        new
        {
            Type = "header",
            Text = new { Type = "plain_text", Text = "🔧 C# Bot Analysis" }
        },
        new
        {
            Type = "section",
            Text = new
            {
                Type = "mrkdwn",
                Text = "*Message Analysis Results:*"
            }
        },
        new
        {
            Type = "section",
            Fields = new[]
            {
                new { Type = "mrkdwn", Text = $"*Length:*\n{message.Length} chars" },
                new { Type = "mrkdwn", Text = $"*Words:*\n{message.Split(' ', StringSplitOptions.RemoveEmptyEntries).Length}" },
                new { Type = "mrkdwn", Text = $"*Uppercase:*\n{message.Count(char.IsUpper)}" },
                new { Type = "mrkdwn", Text = $"*Lowercase:*\n{message.Count(char.IsLower)}" }
            }
        },
        new { Type = "divider" },
        new
        {
            Type = "section",
            Text = new
            {
                Type = "mrkdwn",
                Text = "```json\n" + JsonSerializer.Serialize(new
                {
                    trigger_user = user,
                    trigger_channel = channel,
                    timestamp = timestamp,
                    processed_at = DateTime.UtcNow.ToString("o")
                }, new JsonSerializerOptions { WriteIndented = true }) + "\n```"
            }
        }
    }
});

await Task.Delay(800);

// Example 5: Ephemeral message
SendAction(new
{
    Action = "post_ephemeral",
    Channel = channel,
    User = user,
    Text = "🔐 *Secret Info:* This C# bot is running on .NET 10.0!"
});

await Task.Delay(500);

// Example 6: Progress indicator with updates
SendAction(new
{
    Action = "post_message",
    Channel = channel,
    ThreadTs = timestamp,
    Text = "🔄 Initializing C# bot services...",
    StoreAs = "csharp_progress"
});

await Task.Delay(1000);

SendAction(new
{
    Action = "update_message",
    Channel = channel,
    MessageRef = "csharp_progress",
    Text = "🔄 Loading modules (50%)..."
});

await Task.Delay(1000);

SendAction(new
{
    Action = "update_message",
    Channel = channel,
    MessageRef = "csharp_progress",
    Text = "✅ All C# bot services loaded successfully!"
});

await Task.Delay(500);

// Example 7: Add multiple reactions in sequence
SendAction(new
{
    Action = "add_reaction",
    Channel = channel,
    Timestamp = timestamp,
    Emoji = "heavy_check_mark"
});

await Task.Delay(300);

SendAction(new
{
    Action = "add_reaction",
    Channel = channel,
    Timestamp = timestamp,
    Emoji = "tada"
});

await Task.Delay(500);

// Example 8: Complex interactive message with sections
SendAction(new
{
    Action = "post_blocks",
    Channel = channel,
    ThreadTs = timestamp,
    Text = "C# Bot Summary",
    Blocks = new object[]
    {
        new
        {
            Type = "section",
            Text = new
            {
                Type = "mrkdwn",
                Text = "✨ *C# Bot Demonstration Complete!*\n\nThis bot showcased:"
            }
        },
        new
        {
            Type = "section",
            Text = new
            {
                Type = "mrkdwn",
                Text = "• Text messages & thread replies\n• Emoji reactions\n• Rich formatted blocks\n• JSON code snippets\n• Ephemeral messages\n• Real-time message updates\n• Multi-step progress indicators"
            }
        },
        new { Type = "divider" },
        new
        {
            Type = "context",
            Elements = new object[]
            {
                new
                {
                    Type = "mrkdwn",
                    Text = $"🤖 C# Bot v1.0 | Built with .NET 10.0 | {DateTime.UtcNow:yyyy-MM-dd HH:mm:ss} UTC"
                }
            }
        },
        new
        {
            Type = "actions",
            Elements = new object[]
            {
                new
                {
                    Type = "button",
                    Text = new { Type = "plain_text", Text = "📊 View Stats" },
                    Style = "primary",
                    ActionId = "view_stats"
                },
                new
                {
                    Type = "button",
                    Text = new { Type = "plain_text", Text = "🔄 Run Again" },
                    ActionId = "run_again"
                },
                new
                {
                    Type = "button",
                    Text = new { Type = "plain_text", Text = "ℹ️ Help" },
                    ActionId = "show_help"
                }
            }
        }
    }
});

// Log to stderr (for debugging)
Console.Error.WriteLine($"C# bot completed successfully at {DateTime.UtcNow:o}");

return 0;
