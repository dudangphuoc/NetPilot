namespace Copilot.Modules.Tasks.Extensibility;

public sealed record TaskExportRequest(Guid WorkspaceId, IReadOnlyList<Guid> ItemIds, Guid? TemplateId, string Format);
