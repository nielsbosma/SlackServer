#!/usr/bin/env pwsh
# Test bot that demonstrates various Slack response types via JSON protocol

param(
    [string]$Message = $env:TRIGGER_MESSAGE,
    [string]$Channel = $env:TRIGGER_CHANNEL,
    [string]$Timestamp = $env:TRIGGER_TS,
    [string]$User = $env:TRIGGER_USER
)

function Send-SlackAction {
    param([hashtable]$Action)
    $json = $Action | ConvertTo-Json -Compress -Depth 10
    Write-Output $json
}

# Example 1: Simple text message
Send-SlackAction @{
    action = "post_message"
    channel = $Channel
    text = "🤖 PowerShell Test Bot activated!"
}

Start-Sleep -Milliseconds 500

# Example 2: Add reaction to trigger message
Send-SlackAction @{
    action = "add_reaction"
    channel = $Channel
    timestamp = $Timestamp
    emoji = "rocket"
}

Start-Sleep -Milliseconds 500

# Example 3: Thread reply
Send-SlackAction @{
    action = "post_message"
    channel = $Channel
    thread_ts = $Timestamp
    text = "Processing your request: ``$Message``"
}

Start-Sleep -Milliseconds 800

# Example 4: Rich message with blocks
Send-SlackAction @{
    action = "post_blocks"
    channel = $Channel
    thread_ts = $Timestamp
    blocks = @(
        @{
            type = "header"
            text = @{
                type = "plain_text"
                text = "📊 Bot Status Report"
            }
        }
        @{
            type = "section"
            fields = @(
                @{
                    type = "mrkdwn"
                    text = "*Triggered by:*`n<@$User>"
                }
                @{
                    type = "mrkdwn"
                    text = "*Message:*`n$Message"
                }
                @{
                    type = "mrkdwn"
                    text = "*Status:*`n✅ Success"
                }
                @{
                    type = "mrkdwn"
                    text = "*Response Time:*`n0.5s"
                }
            )
        }
        @{
            type = "divider"
        }
        @{
            type = "context"
            elements = @(
                @{
                    type = "mrkdwn"
                    text = "PowerShell Bot v1.0 | $(Get-Date -Format 'yyyy-MM-dd HH:mm:ss')"
                }
            )
        }
    )
}

Start-Sleep -Milliseconds 800

# Example 5: Ephemeral message (only visible to triggering user)
Send-SlackAction @{
    action = "post_ephemeral"
    channel = $Channel
    user = $User
    text = "🔒 This is a private message only you can see!"
}

Start-Sleep -Milliseconds 500

# Example 6: Update a previous message (store message_ts from post_message response)
$updateTs = [DateTimeOffset]::UtcNow.ToUnixTimeSeconds().ToString() + ".000000"
Send-SlackAction @{
    action = "post_message"
    channel = $Channel
    thread_ts = $Timestamp
    text = "⏳ Processing step 1/3..."
    store_as = "progress_message"
}

Start-Sleep -Milliseconds 1000

Send-SlackAction @{
    action = "update_message"
    channel = $Channel
    message_ref = "progress_message"
    text = "⏳ Processing step 2/3..."
}

Start-Sleep -Milliseconds 1000

Send-SlackAction @{
    action = "update_message"
    channel = $Channel
    message_ref = "progress_message"
    text = "✅ Processing complete! All steps finished."
}

# Example 7: Add multiple reactions
Start-Sleep -Milliseconds 500
Send-SlackAction @{
    action = "add_reaction"
    channel = $Channel
    timestamp = $Timestamp
    emoji = "white_check_mark"
}

# Example 8: Final summary with buttons (using blocks)
Start-Sleep -Milliseconds 500
Send-SlackAction @{
    action = "post_blocks"
    channel = $Channel
    thread_ts = $Timestamp
    text = "Bot execution complete"
    blocks = @(
        @{
            type = "section"
            text = @{
                type = "mrkdwn"
                text = "*🎉 All demonstrations complete!*`n`nThis PowerShell bot demonstrated:`n• Simple messages`n• Reactions`n• Thread replies`n• Rich blocks`n• Ephemeral messages`n• Message updates"
            }
        }
        @{
            type = "actions"
            elements = @(
                @{
                    type = "button"
                    text = @{
                        type = "plain_text"
                        text = "View Logs"
                    }
                    style = "primary"
                    action_id = "view_logs"
                }
                @{
                    type = "button"
                    text = @{
                        type = "plain_text"
                        text = "Restart"
                    }
                    action_id = "restart"
                }
            )
        }
    )
}

Write-Error "PowerShell bot completed successfully (this goes to stderr for logging)" -ErrorAction Continue
exit 0
