using Copilot.Modules.Identity.Persistence;

namespace Copilot.Modules.Identity.RoleMatrixAdmin;

public sealed record RoleMatrixView(List<RoleRow> Roles, IReadOnlyDictionary<string, string[]> Grants, string[] Catalog);
