using System.Text.Json.Nodes;

namespace Copilot.Modules.Tasks.Bot;

public sealed record BotStepInput(Guid WorkspaceId, Guid ProjectId, JsonObject Settings)
{
    public string? Text(string name) => Settings[name] is JsonValue v && v.TryGetValue<string>(out var s) && s.Trim().Length > 0 ? s.Trim() : null;

    public Guid? Id(string name) => Guid.TryParse(Text(name), out var id) ? id : null;
}
