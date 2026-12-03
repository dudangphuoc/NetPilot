namespace Copilot.Modules.Tasks.GitHub.Persistence;

public sealed record MergeRecordRow(string Via, string? Method, Guid? MergedByUser, string MergedByLogin);
