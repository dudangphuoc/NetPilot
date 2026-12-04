using System.Security.Cryptography;
using System.Text;
using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Identity.Access;
using Copilot.Modules.Identity.Persistence;
using Copilot.Security;

namespace Copilot.Modules.Identity.Sessions;

public static class PersonalWorkspace
{
    public static async Task<Guid> CreateAsync(IWriteSession db, Guid userId, string email, string name, DateTimeOffset now, CancellationToken ct)
    {
        var workspaceId = Ids.New();
        await db.InsertWorkspaceAsync(workspaceId, await FreeSlugAsync(db, email, ct), $"{name.Trim()} · personal", now, ct);
        await db.UpsertMemberAsync(workspaceId, userId, Roles.Owner, now, ct);
        return workspaceId;
    }

    private static async Task<string> FreeSlugAsync(IWriteSession db, string email, CancellationToken ct)
    {
        var local = new StringBuilder();
        foreach (var ch in email.Split('@')[0].ToLowerInvariant()) local.Append(char.IsAsciiLetterOrDigit(ch) ? ch : '-');
        var stem = local.ToString().Trim('-');
        if (stem.Length is 0 or > 40) stem = "user";
        for (var i = 0; i < 5; i++)
        {
            var slug = $"{stem}-{Convert.ToHexStringLower(RandomNumberGenerator.GetBytes(2))}";
            if (!await db.WorkspaceSlugTakenAsync(slug, ct)) return slug;
        }
        throw new ConflictException("IAM_SLUG_TAKEN", "Could not pick a workspace slug, try again");
    }
}
