# 🔧 Troubleshooting Guide

Quick solutions to common SlackServer issues.

---

## 🚫 Bot Not Responding

### Symptom
You @mention the bot in Slack, but nothing happens.

### Checklist
- [ ] Is SlackServer running? Check terminal/console
- [ ] Did you invite bot to channel? Try `/invite @YourBot`
- [ ] Is channel ID correct in `config.yaml`?
- [ ] Does message match pattern? Test regex at regex101.com
- [ ] Check logs for "Bot matched message"

### Test Pattern Matching
```powershell
# Test if your message matches the pattern
$message = "@MyBot what is the weather?"
$pattern = "<@\w+>\s+.*"
$message -match $pattern  # Should return True
```

### Check Logs
Look for these log messages:
```
✅ info: Bot 'Question Bot' matched message in C01234
❌ debug: No bots matched the message
```

---

## ⚠️ "config.yaml not found"

### Solution
```bash
# Copy example config
cp config.example.yaml config.yaml

# Or on Windows
copy config.example.yaml config.yaml
```

Make sure you're running from the SlackServer directory:
```bash
cd /path/to/SlackServer
dotnet run
```

---

## 🔑 "Permission denied" / API Errors

### Symptom
Error messages about missing permissions or "not_allowed_token_type"

### Solution

1. **Check Bot Scopes** in Slack App Settings:
   - Go to https://api.slack.com/apps
   - Select your app → OAuth & Permissions
   - Verify these scopes are added:
     - `app_mentions:read`
     - `chat:write`
     - `channels:history`
     - `users:read`

2. **Reinstall App** after adding scopes:
   - Go to "Install App"
   - Click "Reinstall App"
   - Copy the NEW bot token
   - Update `config.yaml` with new token

3. **Check Token Type**:
   - `appToken` must start with `xapp-`
   - `botToken` must start with `xoxb-`

---

## 🔌 "Connection failed" / Not Connecting

### Symptom
```
error: Failed to connect to Slack
error: WebSocket connection error
```

### Solutions

1. **Verify Socket Mode is Enabled**:
   - Slack App → Socket Mode → Toggle ON
   - Must generate app-level token

2. **Check Tokens**:
   ```yaml
   slack:
     appToken: "xapp-1-..."  # ← Must start with xapp-
     botToken: "xoxb-..."     # ← Must start with xoxb-
   ```

3. **Check Firewall**:
   - Socket Mode connects to `wss://wss-*.slack.com`
   - Ensure outbound WebSocket (port 443) is allowed

4. **Try Regenerating Tokens**:
   - Sometimes tokens get corrupted
   - Delete and regenerate both tokens

---

## 📝 Script Not Executing

### Symptom
Bot matches but script doesn't run, or no output

### Checklist

1. **Script Path** - Must be relative to SlackServer directory:
   ```yaml
   script: "pwsh ./scripts/question-bot.ps1"  # ✅ Correct
   script: "question-bot.ps1"                  # ❌ Wrong (missing path)
   ```

2. **Script Permissions** (Linux/Mac):
   ```bash
   chmod +x scripts/question-bot.ps1
   ```

3. **PowerShell Installed**:
   ```bash
   # Check if pwsh is available
   pwsh --version

   # Install if missing
   # Mac: brew install powershell
   # Linux: https://learn.microsoft.com/powershell/scripting/install/installing-powershell-on-linux
   ```

4. **Test Script Manually**:
   ```bash
   # Set environment variables
   export TRIGGER_MESSAGE="test"
   export TRIGGER_CHANNEL="C123"
   export TRIGGER_TS="1234567890.123456"
   export TRIGGER_USER="U123"

   # Run script
   pwsh ./scripts/question-bot.ps1
   ```

5. **Check Timeout**:
   - Default timeout is 30 seconds
   - Increase if script needs more time:
     ```yaml
     timeout: 120  # 2 minutes
     ```

---

## 📤 Script Output Not Appearing

### Symptom
Script runs but bot doesn't post to Slack

### Debug Steps

1. **Check JSON Format**:
   ```powershell
   # Must be valid JSON on single line
   @{action="post_message"; channel="C123"; text="Hello"} | ConvertTo-Json -Compress
   ```

2. **Check Output to stdout** (not stderr):
   ```powershell
   # ✅ Correct - Write to stdout
   Write-Output (ConvertTo-Json -Compress $action)

   # ❌ Wrong - Write to stderr
   Write-Error (ConvertTo-Json -Compress $action)
   ```

3. **Test Script Output**:
   ```bash
   pwsh ./scripts/question-bot.ps1 | head -5
   # Should see JSON lines
   ```

4. **Check Logs** for parsing errors:
   ```
   warning: [Question Bot] Invalid JSON: {...}
   warning: [Question Bot] Missing 'action' field in JSON
   ```

---

## 🔄 Message Not Updating

### Symptom
`update_message` doesn't update the previous message

### Solution

1. **Use `store_as` in first message**:
   ```json
   {"action": "post_message", "channel": "C123", "text": "Loading...", "store_as": "msg1"}
   ```

2. **Reference it in update**:
   ```json
   {"action": "update_message", "channel": "C123", "message_ref": "msg1", "text": "Done!"}
   ```

3. **Both must be in same execution** - References are cleared after bot finishes

---

## 🚀 Bot Responding to Own Messages (Loop)

### Symptom
Bot keeps responding to itself infinitely

### Solution

**Don't worry** - SlackServer automatically ignores messages from bots:
```csharp
// In SlackListenerService.cs
if (!string.IsNullOrEmpty(slackEvent.BotId))
    return;  // Ignore all bot messages
```

If you still see loops, check:
- Bot is posting as itself (not as user)
- Pattern doesn't match bot's own format

---

## 💥 SlackServer Crashes

### Common Causes

1. **Invalid YAML**:
   ```bash
   # Test YAML syntax
   # Use online validator: yamllint.com
   ```

2. **Missing Dependencies**:
   ```bash
   dotnet restore
   dotnet build
   ```

3. **Port Already in Use** (rare with Socket Mode)

4. **Out of Memory** (if processing huge messages):
   - Check message size limits
   - Increase timeout to kill hung processes

---

## 🐌 Slow Response Times

### Causes & Solutions

1. **Script Takes Too Long**:
   - Optimize your CLI tool
   - Increase timeout
   - Show progress with update_message

2. **Network Latency**:
   - Check internet connection
   - SlackNet makes API calls over HTTPS

3. **Rate Limiting**:
   - Slack has rate limits (50+ requests/minute)
   - Add delays between actions in script

---

## 📊 Debugging Tips

### Enable Debug Logging
```yaml
slack:
  logLevel: "Debug"  # Shows all actions and JSON parsing
```

### Watch Logs in Real-Time
```bash
dotnet run | tee slackserver.log
```

### Test Bot Script Directly
```bash
# Set environment variables
export TRIGGER_MESSAGE="@MyBot test question"
export TRIGGER_CHANNEL="C01234ABCDE"
export TRIGGER_TS="1234567890.123456"
export TRIGGER_USER="U01234ABCDE"
export TRIGGER_USER_NAME="testuser"

# Run script and check output
pwsh ./scripts/question-bot.ps1
```

### Validate JSON Output
```bash
pwsh ./scripts/question-bot.ps1 | jq .
# If jq fails, JSON is invalid
```

### Check SlackNet Version
```bash
dotnet list package
# Should show SlackNet 0.17.10
```

---

## 🔍 Common Error Messages

### "No overload for method"
**Cause:** SlackNet API signature changed
**Solution:** Check STATUS.md for known API issues

### "The type or namespace name 'X' does not exist"
**Cause:** Missing using statement
**Solution:** Run `dotnet restore && dotnet build`

### "Process killed due to timeout"
**Cause:** Script took too long
**Solution:** Increase timeout in config

### "Message reference 'X' not found"
**Cause:** Trying to update non-existent reference
**Solution:** Use `store_as` when posting original message

---

## 🆘 Still Stuck?

1. **Check Documentation**:
   - [README.md](README.md) - Full guide
   - [QUICKSTART.md](QUICKSTART.md) - Setup steps
   - [ARCHITECTURE.md](ARCHITECTURE.md) - How it works

2. **Check Example Bots**:
   - `scripts/test-bot.ps1` - Working examples
   - `scripts/question-bot.ps1` - @Mention example

3. **Check Status**:
   - [STATUS.md](STATUS.md) - Known issues

4. **Check Logs**:
   - Look for warnings/errors
   - Enable Debug logging

5. **Test Components**:
   - Test Slack connection: Run `dotnet run`
   - Test bot script: Run manually with env vars
   - Test JSON: Validate with `jq` or online tool

---

## 📋 Quick Diagnostic Checklist

```
[ ] SlackServer builds: dotnet build
[ ] Config exists: ls config.yaml
[ ] Tokens correct: Check xapp- and xoxb- prefixes
[ ] Socket Mode enabled in Slack app
[ ] Bot invited to channel: /invite @YourBot
[ ] Event subscriptions: app_mention added
[ ] Script exists: ls scripts/question-bot.ps1
[ ] Script executable: chmod +x (Linux/Mac)
[ ] PowerShell installed: pwsh --version
[ ] Channel ID correct in config
[ ] Pattern matches message: Test with regex101.com
[ ] Logs show connection: "Connected to Slack"
[ ] Logs show match: "Bot matched message"
```

---

**Need more help?** File an issue on GitHub (when published) with:
- SlackServer version
- Config (with tokens redacted)
- Full error logs
- Steps to reproduce
