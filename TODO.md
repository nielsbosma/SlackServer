# ✅ Setup Checklist

Use this checklist to track your SlackServer setup progress.

---

## 📦 Pre-Setup

- [ ] **Rename Project Folder**
  - Close all terminals, VS Code, and IDEs
  - Rename `TriggerBySlack` → `SlackServer`
  - Reopen in your editor

- [ ] **Verify Prerequisites**
  - [ ] .NET 10.0 SDK installed (`dotnet --version`)
  - [ ] PowerShell installed (`pwsh --version`)
  - [ ] Slack workspace admin access

---

## 🔧 Slack App Setup

Follow [QUICKSTART.md](QUICKSTART.md) for detailed steps.

### Create & Configure App

- [ ] **Create Slack App**
  - Go to https://api.slack.com/apps
  - Create new app "From scratch"
  - Name: `______________________` (your bot name)

- [ ] **Enable Socket Mode**
  - Toggle Socket Mode ON
  - Generate app-level token
  - Save token: `xapp-________________`

- [ ] **Add Bot Scopes**
  - [ ] `app_mentions:read`
  - [ ] `chat:write`
  - [ ] `channels:history`
  - [ ] `users:read`
  - [ ] `reactions:write` (optional)

- [ ] **Subscribe to Events**
  - Enable Event Subscriptions
  - [ ] Add bot event: `app_mention`

- [ ] **Install to Workspace**
  - Click "Install to Workspace"
  - Save bot token: `xoxb-________________`

### Invite to Channel

- [ ] **Get Channel ID**
  - Right-click channel → View details
  - Copy Channel ID: `C________________`

- [ ] **Invite Bot**
  - In Slack: `/invite @YourBotName`

---

## ⚙️ SlackServer Configuration

- [ ] **Copy Config File**
  ```bash
  cp config.example.yaml config.yaml
  ```

- [ ] **Edit config.yaml**
  - [ ] Set `appToken` (from Socket Mode)
  - [ ] Set `botToken` (from OAuth & Permissions)
  - [ ] Set `channelId` (from channel details)
  - [ ] Verify bot name matches your Slack app

- [ ] **Build Project**
  ```bash
  dotnet build
  ```

- [ ] **Build Test Bots**
  ```bash
  cd TestBotCli
  dotnet build -c Release
  cd ..
  ```

---

## 🧪 Testing

- [ ] **Run SlackServer**
  ```bash
  dotnet run
  ```

- [ ] **Verify Connection**
  - Look for: `✅ Connected to Slack! Ready to process bot commands.`

- [ ] **Test @Mention**
  - In Slack: `@YourBot what is the weather?`
  - Bot should respond

- [ ] **Test PowerShell Bot** (optional)
  - In Slack: `test ps`
  - Should see demo with reactions, blocks, updates

- [ ] **Test C# Bot** (optional)
  - In Slack: `test cs`
  - Should see message analysis

---

## 🔧 Customization

- [ ] **Edit question-bot.ps1**
  - Replace demo response with your CLI call
  - Test: `pwsh ./scripts/question-bot.ps1`

- [ ] **Add More Bots** (optional)
  - Copy `question-bot.ps1` template
  - Add new bot config to `config.yaml`
  - Test new bot

---

## 📚 Documentation Review

- [ ] Read [README.md](README.md) - Complete guide
- [ ] Read [QUICKSTART.md](QUICKSTART.md) - Setup steps
- [ ] Skim [ARCHITECTURE.md](ARCHITECTURE.md) - How it works
- [ ] Bookmark [TROUBLESHOOTING.md](TROUBLESHOOTING.md) - For issues

---

## 🚀 Production (Optional)

- [ ] **Security**
  - [ ] Move tokens to environment variables
  - [ ] Add `config.yaml` to `.gitignore` (already done)
  - [ ] Set up secrets management

- [ ] **Deployment**
  - [ ] Choose deployment method (see README.md)
  - [ ] Configure as Windows Service / systemd service
  - [ ] Set up log rotation
  - [ ] Configure auto-restart on failure

- [ ] **Monitoring**
  - [ ] Set up log aggregation
  - [ ] Monitor bot execution times
  - [ ] Set up alerts for errors

---

## 📊 Next Steps

Once everything works:

- [ ] **Integrate Your Tools**
  - Replace demo CLI calls in `question-bot.ps1`
  - Add error handling for your CLI tool
  - Test with real queries

- [ ] **Create More Bots**
  - Help bot for common questions
  - Deploy bot for ChatOps
  - Query bot for database/API calls

- [ ] **Explore Features**
  - Try different message patterns
  - Use Block Kit for rich formatting
  - Experiment with message updates

- [ ] **Share & Iterate**
  - Share bot with team
  - Gather feedback
  - Add new commands as needed

---

## ❓ Having Issues?

- [ ] Check [TROUBLESHOOTING.md](TROUBLESHOOTING.md)
- [ ] Review logs for error messages
- [ ] Test components individually
- [ ] Ask for help (file GitHub issue when published)

---

## 🎉 Success Criteria

You're done when:

✅ SlackServer connects to Slack
✅ Bot responds to @mentions
✅ Messages appear in Slack
✅ Your CLI tool integrates successfully

---

**Ready to start?** Follow this checklist step-by-step!

**Stuck?** Jump to the relevant section in [QUICKSTART.md](QUICKSTART.md) or [TROUBLESHOOTING.md](TROUBLESHOOTING.md)
