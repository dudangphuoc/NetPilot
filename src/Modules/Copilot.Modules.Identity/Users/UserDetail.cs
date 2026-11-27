using Copilot.Modules.Identity.Persistence;

namespace Copilot.Modules.Identity.Users;

public sealed record UserDetail(UserAdminRow User, List<MembershipRow> Workspaces);
