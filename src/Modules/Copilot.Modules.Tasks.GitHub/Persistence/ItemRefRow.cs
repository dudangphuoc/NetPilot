namespace Copilot.Modules.Tasks.GitHub.Persistence;

public sealed record ItemRefRow(Guid Id, Guid? ProjectId, string Key);
