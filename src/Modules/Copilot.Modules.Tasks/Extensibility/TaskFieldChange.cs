namespace Copilot.Modules.Tasks.Extensibility;

public sealed record TaskFieldChange(string Field, string? OldJson, string? NewJson);
