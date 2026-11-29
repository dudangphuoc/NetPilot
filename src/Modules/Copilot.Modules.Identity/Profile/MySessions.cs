using Copilot.Modules.Identity.Persistence;

namespace Copilot.Modules.Identity.Profile;

public sealed record MySessions(IReadOnlyList<UserSessionRow> Sessions, Guid? Current);
