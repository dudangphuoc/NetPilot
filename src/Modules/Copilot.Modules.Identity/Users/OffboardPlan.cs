namespace Copilot.Modules.Identity.Users;

public sealed record OffboardPlan(Guid DefaultTo, IReadOnlyDictionary<Guid, Guid> PerProject);
