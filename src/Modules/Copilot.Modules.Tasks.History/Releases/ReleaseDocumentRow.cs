namespace Copilot.Modules.Tasks.History.Releases;

public sealed record ReleaseDocumentRow(Guid Id, Guid ReleaseId, string Kind, string Body, string DraftSource, Guid? UpdatedBy, DateTimeOffset UpdatedAt);
