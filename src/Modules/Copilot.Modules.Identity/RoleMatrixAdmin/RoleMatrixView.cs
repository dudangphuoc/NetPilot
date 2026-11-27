using Copilot.Modules.Identity.Persistence;

namespace Copilot.Modules.Identity.RoleMatrixAdmin;

/// <summary>Roles in order with the permissions each grants ("*" = all), and the permission catalogue.</summary>
public sealed record RoleMatrixView(List<RoleRow> Roles, IReadOnlyDictionary<string, string[]> Grants, string[] Catalog);
