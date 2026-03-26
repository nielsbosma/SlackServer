# SlackServer - Design Document

## Overview

**SlackServer** is a flexible Slack bot framework that allows you to create multiple bots powered by local CLI scripts (PowerShell, Python, C#, etc.). Bots communicate with Slack through a JSON protocol, enabling rich interactions without requiring scripts to implement Slack API directly.

## Architecture

```
┌─────────────────────────────────────────────────────────────┐
│                        Slack Workspace                       │
│  - Channels                                                  │
│  - Direct Messages                                           │
│  - Interactive Components                                    │
└──────────────────────┬──────────────────────────────────────┘
                       │ Socket Mode / Events API
                       │
┌──────────────────────▼──────────────────────────────────────┐
│                     SlackServer (.NET)                       │
│  ┌────────────────────────────────────────────────────────┐ │
│  │ SlackListenerService                                   │ │
│  │  - Receives Slack events (messages, interactions)      │ │
│  │  - Matches events to bot configurations                │ │
│  │  - Triggers appropriate bot scripts                    │ │
│  └────────────────────┬───────────────────────────────────┘ │
│                       │                                      │
│  ┌────────────────────▼───────────────────────────────────┐ │
│  │ BotExecutor                                            │ │
│  │  - Spawns bot process (pwsh/python/dotnet/etc)        │ │
│  │  - Streams stdout (JSON protocol)                      │ │
│  │  - Captures stderr (logs)                              │ │
│  │  - Manages timeouts & cancellation                     │ │
│  └────────────────────┬───────────────────────────────────┘ │
│                       │                                      │
│  ┌────────────────────▼───────────────────────────────────┐ │
│  │ ActionProcessor                                        │ │
│  │  - Parses JSON actions from bot stdout                 │ │
│  │  - Executes Slack API calls                            │ │
│  │  - Maintains message reference store                   │ │
│  │  - Handles errors & retries                            │ │
│  └────────────────────────────────────────────────────────┘ │
└─────────────────────────────────────────────────────────────┘
                       │
       ┌───────────────┼───────────────┐
       │               │               │
┌──────▼─────┐  ┌─────▼──────┐  ┌────▼──────┐
│ PowerShell │  │   Python   │  │   C# CLI  │
│    Bot     │  │    Bot     │  │    Bot    │
└────────────┘  └────────────┘  └───────────┘
```

## Configuration

### config.yaml Structure

```yaml
slack:
  appToken: "xapp-..."      # Socket Mode app-level token
  botToken: "xoxb-..."      # Bot user OAuth token
  logLevel: "Information"   # Logging level

bots:
  - name: "Deploy Bot"
    description: "Handles deployment commands"
    type: channel                    # channel | bot_dm | all
    channelId: "C01234ABCDE"        # Required for type: channel
    messagePattern: "^deploy.*"      # Regex to match incoming messages
    script: "pwsh ./scripts/deploy-bot.ps1"
    workingDirectory: "C:\\bots"
    timeout: 120                     # Seconds
    environment:                     # Optional env vars passed to script
      DEPLOY_ENV: "staging"

  - name: "AI Assistant"
    description: "General purpose AI assistant"
    type: bot_dm                     # Only responds to DMs
    script: "python ./bots/ai-assistant/main.py"
    timeout: 60

  - name: "Test Bot C#"
    description: "C# test bot demonstrating various responses"
    type: channel
    channelId: "C9876TEST"
    messagePattern: "^test.*"
    script: "dotnet run --project ./TestBotCli"
    timeout: 30
```

## JSON Protocol

Bots communicate with SlackServer by outputting **line-delimited JSON** (NDJSON) to stdout. Each line represents a single Slack action.

### Environment Variables Passed to Bots

```bash
TRIGGER_MESSAGE    # The message text that triggered the bot
TRIGGER_CHANNEL    # Channel ID where message was sent
TRIGGER_TS         # Message timestamp (unique ID)
TRIGGER_USER       # User ID who sent the message
TRIGGER_USER_NAME  # Username (display name)
BOT_NAME           # Name of the bot from config
```

### Action Types

#### 1. post_message
Post a new message to a channel or thread.

```json
{
  "action": "post_message",
  "channel": "$TRIGGER_CHANNEL",
  "text": "Hello from bot!",
  "thread_ts": "$TRIGGER_TS",
  "store_as": "my_message_ref"
}
```

**Fields:**
- `action` (string, required): `"post_message"`
- `channel` (string, required): Channel ID
- `text` (string, required): Message text (markdown supported)
- `thread_ts` (string, optional): Post in thread of this message
- `store_as` (string, optional): Reference name for later updates

**Returns:** Message timestamp stored under `store_as` key

---

#### 2. update_message
Update a previously posted message.

```json
{
  "action": "update_message",
  "channel": "$TRIGGER_CHANNEL",
  "message_ref": "my_message_ref",
  "text": "Updated message!"
}
```

**Fields:**
- `action` (string, required): `"update_message"`
- `channel` (string, required): Channel ID
- `message_ref` (string, required): Reference from `store_as`
- `text` (string, required): New message text

---

#### 3. delete_message
Delete a message.

```json
{
  "action": "delete_message",
  "channel": "$TRIGGER_CHANNEL",
  "message_ref": "my_message_ref"
}
```

**Fields:**
- `action` (string, required): `"delete_message"`
- `channel` (string, required): Channel ID
- `message_ref` (string, required): Reference to message

---

#### 4. add_reaction
Add emoji reaction to a message.

```json
{
  "action": "add_reaction",
  "channel": "$TRIGGER_CHANNEL",
  "timestamp": "$TRIGGER_TS",
  "emoji": "rocket"
}
```

**Fields:**
- `action` (string, required): `"add_reaction"`
- `channel` (string, required): Channel ID
- `timestamp` (string, required): Message timestamp
- `emoji` (string, required): Emoji name (without colons)

---

#### 5. remove_reaction
Remove emoji reaction from a message.

```json
{
  "action": "remove_reaction",
  "channel": "$TRIGGER_CHANNEL",
  "timestamp": "$TRIGGER_TS",
  "emoji": "rocket"
}
```

---

#### 6. post_blocks
Post a message with rich Block Kit formatting.

```json
{
  "action": "post_blocks",
  "channel": "$TRIGGER_CHANNEL",
  "text": "Fallback text",
  "thread_ts": "$TRIGGER_TS",
  "blocks": [
    {
      "type": "header",
      "text": {
        "type": "plain_text",
        "text": "📊 Report"
      }
    },
    {
      "type": "section",
      "text": {
        "type": "mrkdwn",
        "text": "*Status:* ✅ Success"
      }
    }
  ],
  "store_as": "report_message"
}
```

**Fields:**
- `action` (string, required): `"post_blocks"`
- `channel` (string, required): Channel ID
- `text` (string, required): Fallback text for notifications
- `blocks` (array, required): Array of Block Kit blocks
- `thread_ts` (string, optional): Post in thread
- `store_as` (string, optional): Reference name

**Block Kit Reference:** https://api.slack.com/block-kit

---

#### 7. update_blocks
Update a message with new blocks.

```json
{
  "action": "update_blocks",
  "channel": "$TRIGGER_CHANNEL",
  "message_ref": "report_message",
  "text": "Updated report",
  "blocks": [...]
}
```

---

#### 8. post_ephemeral
Post a message visible only to a specific user.

```json
{
  "action": "post_ephemeral",
  "channel": "$TRIGGER_CHANNEL",
  "user": "$TRIGGER_USER",
  "text": "🔒 This is private!"
}
```

**Fields:**
- `action` (string, required): `"post_ephemeral"`
- `channel` (string, required): Channel ID
- `user` (string, required): User ID who will see the message
- `text` (string, required): Message text

---

#### 9. upload_file
Upload a file or snippet to Slack.

```json
{
  "action": "upload_file",
  "channel": "$TRIGGER_CHANNEL",
  "thread_ts": "$TRIGGER_TS",
  "filename": "report.txt",
  "content": "This is the file content...",
  "title": "Daily Report",
  "initial_comment": "Here's today's report"
}
```

**Fields:**
- `action` (string, required): `"upload_file"`
- `channel` (string, required): Channel ID
- `content` (string, required): File content
- `filename` (string, required): Filename
- `title` (string, optional): File title
- `initial_comment` (string, optional): Message with file
- `thread_ts` (string, optional): Upload in thread

---

#### 10. open_modal
Open an interactive modal dialog.

```json
{
  "action": "open_modal",
  "trigger_id": "$TRIGGER_ID",
  "view": {
    "type": "modal",
    "title": {
      "type": "plain_text",
      "text": "My Modal"
    },
    "blocks": [...]
  }
}
```

**Note:** Modals require a `trigger_id` which is only available from slash commands or interactive components (future feature).

---

#### 11. log
Send a log message (visible in SlackServer logs, not sent to Slack).

```json
{
  "action": "log",
  "level": "info",
  "message": "Processing step 3 of 5..."
}
```

**Fields:**
- `action` (string, required): `"log"`
- `level` (string, required): `"debug"` | `"info"` | `"warning"` | `"error"`
- `message` (string, required): Log message

---

## Example Bots

### PowerShell Bot Example

```powershell
#!/usr/bin/env pwsh

$Message = $env:TRIGGER_MESSAGE
$Channel = $env:TRIGGER_CHANNEL
$Timestamp = $env:TRIGGER_TS

function Send-Action($Action) {
    $Action | ConvertTo-Json -Compress | Write-Output
}

# React to show we're processing
Send-Action @{
    action = "add_reaction"
    channel = $Channel
    timestamp = $Timestamp
    emoji = "hourglass"
}

# Post progress message
Send-Action @{
    action = "post_message"
    channel = $Channel
    thread_ts = $Timestamp
    text = "⏳ Processing your request..."
    store_as = "progress"
}

# Do some work
Start-Sleep -Seconds 2

# Update the message
Send-Action @{
    action = "update_message"
    channel = $Channel
    message_ref = "progress"
    text = "✅ Done!"
}

# Final reaction
Send-Action @{
    action = "add_reaction"
    channel = $Channel
    timestamp = $Timestamp
    emoji = "white_check_mark"
}
```

### C# Bot Example

```csharp
using System.Text.Json;

var channel = Environment.GetEnvironmentVariable("TRIGGER_CHANNEL")!;
var timestamp = Environment.GetEnvironmentVariable("TRIGGER_TS")!;
var message = Environment.GetEnvironmentVariable("TRIGGER_MESSAGE")!;

void Send(object action) =>
    Console.WriteLine(JsonSerializer.Serialize(action,
        new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower }));

Send(new {
    Action = "add_reaction",
    Channel = channel,
    Timestamp = timestamp,
    Emoji = "eyes"
});

Send(new {
    Action = "post_message",
    Channel = channel,
    ThreadTs = timestamp,
    Text = $"I received: {message}"
});
```

### Python Bot Example

```python
#!/usr/bin/env python3
import os
import json
import time

channel = os.getenv('TRIGGER_CHANNEL')
timestamp = os.getenv('TRIGGER_TS')
message = os.getenv('TRIGGER_MESSAGE')

def send(action):
    print(json.dumps(action))

send({
    'action': 'add_reaction',
    'channel': channel,
    'timestamp': timestamp,
    'emoji': 'robot_face'
})

send({
    'action': 'post_message',
    'channel': channel,
    'thread_ts': timestamp,
    'text': f'Python bot received: {message}'
})
```

## Implementation Plan

### Phase 1: Core Protocol ✅ (Current State)
- [x] Basic command execution
- [x] Environment variable passing
- [x] stdout/stderr capture

### Phase 2: JSON Protocol (Next)
- [ ] Refactor to new bot configuration structure
- [ ] Implement ActionProcessor to parse JSON actions
- [ ] Implement message reference store
- [ ] Add actions: `post_message`, `update_message`, `add_reaction`

### Phase 3: Rich Messaging
- [ ] Add `post_blocks`, `update_blocks`
- [ ] Add `post_ephemeral`
- [ ] Add `upload_file`
- [ ] Add `delete_message`, `remove_reaction`

### Phase 4: Interactive Components
- [ ] Slash command support
- [ ] Button/action handling
- [ ] Modal dialogs
- [ ] Message shortcuts

### Phase 5: Advanced Features
- [ ] Bot state management
- [ ] Rate limiting per bot
- [ ] Retry logic for failed actions
- [ ] Bot metrics & monitoring
- [ ] Multi-workspace support

## Security Considerations

1. **Command Injection**: Bot scripts are executed via shell - ensure proper input sanitization
2. **Token Security**: Store Slack tokens in environment variables or secrets management
3. **Timeout Protection**: All bots have configurable timeouts to prevent hung processes
4. **Output Limits**: Limit stdout/stderr buffer sizes to prevent memory issues
5. **Working Directory**: Bots run in configured working directories, not system directories

## Testing Strategy

1. **Unit Tests**: Test ActionProcessor JSON parsing and Slack API wrappers
2. **Integration Tests**: Test bot execution and action processing end-to-end
3. **Test Bots**: Provided PowerShell and C# test bots demonstrate all features
4. **Manual Testing**: Test in real Slack workspace with various scenarios

## Deployment

### As Windows Service
```powershell
sc.exe create SlackServer binPath="C:\SlackServer\SlackServer.exe"
sc.exe start SlackServer
```

### As Systemd Service (Linux)
```bash
sudo systemctl enable slackserver
sudo systemctl start slackserver
```

### As Container
```dockerfile
FROM mcr.microsoft.com/dotnet/runtime:10.0
COPY publish/ /app
WORKDIR /app
ENTRYPOINT ["dotnet", "SlackServer.dll"]
```

## Future Enhancements

- Web dashboard for monitoring bot activity
- Bot marketplace/registry
- Hot-reload configuration changes
- Multi-language SDK for bots
- GraphQL API for advanced bot queries
- Distributed bot execution across multiple servers
