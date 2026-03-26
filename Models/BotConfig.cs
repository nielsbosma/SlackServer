using YamlDotNet.Serialization;

namespace SlackServer.Models;

public class SlackServerConfig
{
    [YamlMember(Alias = "slack")]
    public SlackConfig Slack { get; set; } = new();

    [YamlMember(Alias = "bots")]
    public List<BotDefinition> Bots { get; set; } = [];
}

public class SlackConfig
{
    [YamlMember(Alias = "appToken")]
    public string AppToken { get; set; } = "";

    [YamlMember(Alias = "botToken")]
    public string BotToken { get; set; } = "";

    [YamlMember(Alias = "logLevel")]
    public string LogLevel { get; set; } = "Information";
}

public class BotDefinition
{
    [YamlMember(Alias = "name")]
    public string Name { get; set; } = "";

    [YamlMember(Alias = "description")]
    public string? Description { get; set; }

    [YamlMember(Alias = "type")]
    public string Type { get; set; } = "channel";  // channel | bot_dm | all

    [YamlMember(Alias = "channelId")]
    public string? ChannelId { get; set; }

    [YamlMember(Alias = "messagePattern")]
    public string MessagePattern { get; set; } = ".*";

    [YamlMember(Alias = "script")]
    public string Script { get; set; } = "";

    [YamlMember(Alias = "workingDirectory")]
    public string? WorkingDirectory { get; set; }

    [YamlMember(Alias = "timeout")]
    public int Timeout { get; set; } = 30;

    [YamlMember(Alias = "environment")]
    public Dictionary<string, string>? Environment { get; set; }
}
