# 🚀 Quick Start: @Mention Bot in 15 Minutes

Follow these steps to create a Slack bot that responds when @mentioned in a channel.

## ☑️ Prerequisites

- ✅ Slack workspace (where you have permission to add apps)
- ✅ .NET 10.0 SDK installed
- ✅ PowerShell (pwsh) installed

## 📝 Step-by-Step Setup

### 1️⃣ Create Slack App (5 minutes)

**Go to:** https://api.slack.com/apps

1. Click **"Create New App"** → **"From scratch"**
2. App Name: `MyBot` (this will be your @mention name)
3. Select your workspace → Click **"Create App"**

### 2️⃣ Enable Socket Mode (1 minute)

1. Click **"Socket Mode"** in left sidebar
2. Toggle **ON**
3. Token Name: `Connection Token`
4. Click **"Generate"**
5. **📋 COPY THE TOKEN** (starts with `xapp-`) → Save it somewhere!

### 3️⃣ Add Permissions (2 minutes)

1. Click **"OAuth & Permissions"** in left sidebar
2. Scroll to **"Bot Token Scopes"**
3. Click **"Add an OAuth Scope"** and add:
   - `app_mentions:read`
   - `chat:write`
   - `channels:history`
   - `users:read`

### 4️⃣ Subscribe to Events (1 minute)

1. Click **"Event Subscriptions"** in left sidebar
2. Toggle **"Enable Events"** to ON
3. Under **"Subscribe to bot events"**, click **"Add Bot User Event"**
4. Add: `app_mention`
5. Click **"Save Changes"**

### 5️⃣ Install Bot (1 minute)

1. Click **"Install App"** in left sidebar
2. Click **"Install to Workspace"**
3. Click **"Allow"**
4. **📋 COPY THE BOT TOKEN** (starts with `xoxb-`) → Save it!

### 6️⃣ Invite Bot to Channel (30 seconds)

1. Open Slack → Go to your test channel
2. Type: `/invite @MyBot`
3. Press Enter

### 7️⃣ Get Channel ID (30 seconds)

1. Right-click the channel name
2. Click **"View channel details"**
3. Scroll down → **📋 COPY THE CHANNEL ID** (starts with `C`, like `C01234ABCDE`)

### 8️⃣ Configure SlackServer (2 minutes)

```bash
# Copy example config
cp config.example.yaml config.yaml

# Edit config.yaml with your values
```

**Edit these 3 lines in `config.yaml`:**

```yaml
slack:
  appToken: "xapp-YOUR-TOKEN-HERE"     # ← Paste token from Step 2
  botToken: "xoxb-YOUR-TOKEN-HERE"     # ← Paste token from Step 5

bots:
  - name: "Question Bot"
    type: channel
    channelId: "C01234ABCDE"           # ← Paste channel ID from Step 7
    messagePattern: "<@\\w+>\\s+.*"
    script: "pwsh ./scripts/question-bot.ps1"
    timeout: 30
```

### 9️⃣ Run SlackServer (1 minute)

```bash
# Build and run
dotnet run
```

✅ **Expected output:**
```
info: Loaded 1 bot(s) from config.yaml
info:   - Question Bot: channel | <@\w+>\s+.* | pwsh ./scripts/question-bot.ps1
info: Connecting to Slack via Socket Mode...
info: ✅ Connected to Slack! Ready to process bot commands.
```

### 🔟 Test Your Bot! (30 seconds)

1. Open Slack → Go to your channel
2. Type: `@MyBot what is the weather?`
3. Press Enter

🎉 **Your bot should respond with a message and rich formatting!**

---

## 🔧 Customize Your Bot

### Integrate Your CLI Tool

Edit `scripts/question-bot.ps1` around line 40:

```powershell
# Replace this demo code:
$answer = "Demo response"

# With your actual CLI call:
$answer = python ./my-tool.py $question | Out-String

# Or:
$answer = dotnet run --project ./MyCliTool -- $question | Out-String

# Or:
$answer = curl -s "https://api.example.com/ask?q=$question"
```

### Change When Bot Responds

**Respond to any message containing "help":**
```yaml
messagePattern: ".*help.*"
```

**Respond only to @mentions:**
```yaml
messagePattern: "<@\\w+>\\s+.*"
```

**Respond to commands like "!ask question":**
```yaml
messagePattern: "^!ask\\s+.*"
```

### Add More Bots

```yaml
bots:
  - name: "Question Bot"
    channelId: "C01234ABCDE"
    messagePattern: "<@\\w+>\\s+.*"
    script: "pwsh ./scripts/question-bot.ps1"
    timeout: 30

  - name: "Help Bot"
    channelId: "C01234ABCDE"
    messagePattern: "^help"
    script: "pwsh ./scripts/help-bot.ps1"
    timeout: 10

  - name: "Deploy Bot"
    channelId: "C01234ABCDE"
    messagePattern: "^deploy (staging|production)"
    script: "pwsh ./scripts/deploy.ps1"
    timeout: 120
```

---

## 🐛 Troubleshooting

### ❌ "config.yaml not found"
```bash
cp config.example.yaml config.yaml
```

### ❌ Bot doesn't respond
1. Check logs for "Bot matched message"
2. Verify channel ID is correct
3. Make sure bot is invited to channel (`/invite @MyBot`)

### ❌ "Permission denied" error
1. Go to Slack App → **OAuth & Permissions**
2. Verify `app_mentions:read` and `chat:write` are added
3. Click **"Reinstall App"**

### ❌ Script not found
```bash
# Make sure scripts directory exists
ls scripts/

# Make script executable (Linux/Mac)
chmod +x scripts/question-bot.ps1
```

### ❌ PowerShell not found
```bash
# Install PowerShell
# Windows: Already installed
# Mac: brew install powershell
# Linux: https://learn.microsoft.com/powershell/scripting/install/installing-powershell-on-linux
```

---

## 📚 Next Steps

- **Read [README.md](README.md)** for complete documentation
- **Read [DESIGN.md](DESIGN.md)** for JSON protocol details
- **Check [config.example.yaml](config.example.yaml)** for more examples
- **Run test bots**: Send `test ps` or `test cs` in channel

---

## 💡 Example Bot Scripts

### Simple Echo Bot
```powershell
#!/usr/bin/env pwsh
$message = $env:TRIGGER_MESSAGE
$channel = $env:TRIGGER_CHANNEL
$ts = $env:TRIGGER_TS

@{
    action = "post_message"
    channel = $channel
    thread_ts = $ts
    text = "Echo: $message"
} | ConvertTo-Json -Compress | Write-Output
```

### Python Bot
```python
#!/usr/bin/env python3
import os, json

print(json.dumps({
    'action': 'post_message',
    'channel': os.getenv('TRIGGER_CHANNEL'),
    'thread_ts': os.getenv('TRIGGER_TS'),
    'text': f"Python says: {os.getenv('TRIGGER_MESSAGE')}"
}))
```

---

**Got stuck?** Check [README.md](README.md) for detailed troubleshooting!

**Working?** 🎉 Congratulations! Now customize `question-bot.ps1` to call your CLI tools!
