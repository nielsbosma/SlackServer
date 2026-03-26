#!/usr/bin/env pwsh
# Question bot - responds to @mentions with CLI tool output

param(
    [string]$Message = $env:TRIGGER_MESSAGE,
    [string]$Channel = $env:TRIGGER_CHANNEL,
    [string]$Timestamp = $env:TRIGGER_TS,
    [string]$User = $env:TRIGGER_USER,
    [string]$UserName = $env:TRIGGER_USER_NAME
)

function Send-SlackAction {
    param([hashtable]$Action)
    $json = $Action | ConvertTo-Json -Compress -Depth 10
    Write-Output $json
}

# Extract the question (remove the @mention part)
# Slack sends @mentions as <@U01234ABCDE>
$question = $Message -replace '<@\w+>\s*', ''

if ([string]::IsNullOrWhiteSpace($question)) {
    Send-SlackAction @{
        action = "post_message"
        channel = $Channel
        thread_ts = $Timestamp
        text = "👋 Hi! Ask me a question by @mentioning me followed by your question!"
    }
    exit 0
}

# Post a "thinking" message
Send-SlackAction @{
    action = "post_message"
    channel = $Channel
    thread_ts = $Timestamp
    text = "🤔 Let me think about that..."
    store_as = "thinking_msg"
}

Start-Sleep -Milliseconds 800

# ============================================
# THIS IS WHERE YOU CALL YOUR CLI TOOL
# ============================================
# Example 1: Call a Python CLI
# $answer = python ./my-tool.py $question 2>&1 | Out-String

# Example 2: Call a .NET CLI
# $answer = dotnet run --project ./MyCliTool -- $question 2>&1 | Out-String

# Example 3: Call an external API
# $answer = curl -s "https://api.example.com/query?q=$question"

# For demo purposes, we'll create a simple response
$answer = @"
You asked: "$question"

📋 **Example CLI Integration:**

**Python:**
``````powershell
`$result = python ./my-tool.py "$question"
``````

**C# / .NET:**
``````powershell
`$result = dotnet run --project ./MyCliTool -- "$question"
``````

**Bash Script:**
``````powershell
`$result = bash ./my-script.sh "$question"
``````

**API Call:**
``````powershell
`$result = curl -s "https://api.example.com/query?q=$question"
``````

Replace this section in scripts/question-bot.ps1 with your actual CLI call!
"@

# Update the thinking message with the answer
Send-SlackAction @{
    action = "update_message"
    channel = $Channel
    message_ref = "thinking_msg"
    text = "✅ *Answer:*`n`n$answer"
}

# Optionally post a rich formatted response
Send-SlackAction @{
    action = "post_blocks"
    channel = $Channel
    thread_ts = $Timestamp
    text = "Response from Question Bot"
    blocks = @(
        @{
            type = "header"
            text = @{
                type = "plain_text"
                text = "🤖 Question Bot Response"
            }
        }
        @{
            type = "section"
            fields = @(
                @{
                    type = "mrkdwn"
                    text = "*Asked by:*`n<@$User>"
                }
                @{
                    type = "mrkdwn"
                    text = "*Processed at:*`n$(Get-Date -Format 'yyyy-MM-dd HH:mm:ss')"
                }
            )
        }
        @{
            type = "divider"
        }
        @{
            type = "section"
            text = @{
                type = "mrkdwn"
                text = "*Your Question:*`n> $question"
            }
        }
        @{
            type = "section"
            text = @{
                type = "mrkdwn"
                text = "*Answer:*`n$answer"
            }
        }
        @{
            type = "context"
            elements = @(
                @{
                    type = "mrkdwn"
                    text = "💡 _Tip: Edit this script to integrate your own CLI tools!_"
                }
            )
        }
    )
}

Write-Error "Question bot completed successfully" -ErrorAction Continue
exit 0
