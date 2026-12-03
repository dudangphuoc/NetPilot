namespace Copilot.Modules.Tasks.Handover;

public sealed record OrphanedWorkRow(Guid ProjectId, string ProjectKey, string Kind, Guid RefId, string Title, Guid UserId);
