namespace Copilot.Modules.Tasks.Access;

public sealed record ProjectAuditEntry(ProjectAuditRow Row, string ActorName, string TargetName);
