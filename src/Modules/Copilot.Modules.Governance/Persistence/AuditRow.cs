namespace Copilot.Modules.Governance.Persistence;

public sealed record AuditRow(Guid Id, DateTimeOffset At, Guid? Actor, string Action, string Target, string Detail);
