using Copilot.Modules.Identity.Persistence;

namespace Copilot.Modules.Identity.Profile;

/// <summary>Active sessions and which one is the caller's.</summary>
public sealed record MySessions(IReadOnlyList<UserSessionRow> Sessions, Guid? Current);
