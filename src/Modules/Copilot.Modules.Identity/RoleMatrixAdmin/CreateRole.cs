using System.Text.RegularExpressions;
using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Identity.Access;
using Copilot.Modules.Identity.Persistence;
using Copilot.Security;

namespace Copilot.Modules.Identity.RoleMatrixAdmin;

/// <summary>Add a custom role (instance admins), optionally starting from another role's permissions.</summary>
[Access(AccessKind.InstanceAdmin)]
public sealed partial record CreateRoleCommand(string Name, string Label, string? CopyFrom = null) : ICommand<bool>
{
    [GeneratedRegex("^[a-z][a-z0-9-]{1,31}$")]
    public static partial Regex NameRx();
}

/// <summary>Handles <see cref="CreateRoleCommand"/>.</summary>
public sealed class CreateRoleCommandHandler(IWriteSession db, RoleMatrix matrix, IClock clock, IAfterCommit after) : ICommandHandler<CreateRoleCommand, bool>
{
    public async ValueTask<bool> Handle(CreateRoleCommand c, CancellationToken ct)
    {
        IdentityRules.Require(("name", CreateRoleCommand.NameRx().IsMatch(c.Name), "2–32 lowercase letters, digits or '-'"),
            ("label", IdentityRules.IsName(c.Label), "1–80 characters"));
        if (await matrix.ExistsAsync(c.Name, ct)) throw new ConflictException("IAM_ROLE_EXISTS", "This role exists");
        await db.InsertRoleAsync(c.Name, c.Label.Trim(), 100, clock.UtcNow, ct);
        if (c.CopyFrom is { } from && (await matrix.ExpandedAsync(ct)).TryGetValue(from, out var perms))
            foreach (var p in perms) await db.GrantRolePermissionAsync(c.Name, p, ct);
        after.Enqueue("iam.roles", _ => { matrix.Invalidate(); return Task.CompletedTask; });
        return true;
    }
}
