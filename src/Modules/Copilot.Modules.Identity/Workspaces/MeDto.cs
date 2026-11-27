using Copilot.Modules.Identity.Persistence;

namespace Copilot.Modules.Identity.Workspaces;

public sealed record MeDto(UserRow User, Guid? KeyWorkspaceId, IReadOnlyList<MembershipRow> Workspaces, IReadOnlyDictionary<string, string[]> Permissions);
