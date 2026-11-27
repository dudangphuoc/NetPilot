using Copilot.Cqrs;
using Copilot.Modules.Identity.Keys;
using Copilot.Modules.Identity.Workspaces;
using Npgsql;

namespace Copilot.Scenarios;

public static partial class IdentityScenarios
{
    private static async Task<string> KeyFor(IdentityFixture f, IdentityState s, string email, string? role)
    {
        await f.AsBearer("Bearer " + s.OwnerKey, m => m.Send(new CreateUserCommand(email, email)).AsTask());
        if (role is not null) await f.AsBearer("Bearer " + s.OwnerKey, m => m.Send(new SetMemberRoleCommand(s.WorkspaceId, email, role)).AsTask());
        return await f.IssueKeyAsync(email);
    }

    private static async Task<string?> ViewerForbidden(IdentityFixture f, IdentityState s)
    {
        var viewer = await KeyFor(f, s, "viewer@copilot.local", "member");
        var create = new CreateEmbedKeyCommand(s.WorkspaceId, "hello", "web", ["https://app.example.com"], 60);
        var denied = await Throws<ForbiddenException>(() => f.AsBearer("Bearer " + viewer, m => m.Send(create).AsTask()));
        var owner = await f.AsBearer("Bearer " + s.OwnerKey, m => m.Send(create).AsTask());
        return Expect(denied?.Reason == "IAM_PERMISSION_DENIED", "viewer allowed") ?? Expect(owner.Token.StartsWith("cpe_", StringComparison.Ordinal), "owner denied");
    }

    private static async Task<string?> NonMember(IdentityFixture f, IdentityState s)
    {
        var outsider = await KeyFor(f, s, "outsider@copilot.local", null);
        var denied = await Throws<ForbiddenException>(() => f.AsBearer("Bearer " + outsider, m => m.Query(new ListEmbedKeysQuery(s.WorkspaceId)).AsTask()));
        return Expect(denied is not null, "outsider allowed");
    }

    private static async Task<string?> ScopedKey(IdentityFixture f, IdentityState s)
    {
        var other = await f.AsBearer("Bearer " + s.OwnerKey, m => m.Send(new CreateWorkspaceCommand("other", "Khác")).AsTask());
        var scoped = await f.AsBearer("Bearer " + s.OwnerKey, m => m.Send(new CreateApiKeyCommand("demo only", s.WorkspaceId)).AsTask());
        var bearer = "Bearer " + scoped.Token;
        var inside = await f.AsBearer(bearer, m => m.Query(new ListEmbedKeysQuery(s.WorkspaceId)).AsTask());
        var outside = await Throws<ForbiddenException>(() => f.AsBearer(bearer, m => m.Query(new ListEmbedKeysQuery(other)).AsTask()));
        var create = await Throws<ForbiddenException>(() => f.AsBearer(bearer, m => m.Send(new CreateWorkspaceCommand("third", "Ba")).AsTask()));
        var me = await f.AsBearer(bearer, m => m.Query(new GetMeQuery()).AsTask());
        return Expect(inside.Count == 1, "inside list") ?? Expect(outside is not null, "reached other workspace")
            ?? Expect(create?.Reason == "IAM_KEY_SCOPED", "scoped key created a workspace") ?? Expect(me.Workspaces.Count == 1, $"me shows {me.Workspaces.Count} workspaces");
    }

    private static async Task<string?> RevokedKey(IdentityFixture f, IdentityState s)
    {
        var key = await f.AsBearer("Bearer " + s.OwnerKey, m => m.Send(new CreateApiKeyCommand("short-lived")).AsTask());
        var before = await f.Authenticates("Bearer " + key.Token);
        await f.AsBearer("Bearer " + s.OwnerKey, m => m.Send(new RevokeApiKeyCommand(key.Id)).AsTask());
        var again = await Throws<NotFoundException>(() => f.AsBearer("Bearer " + s.OwnerKey, m => m.Send(new RevokeApiKeyCommand(key.Id)).AsTask()));
        return Expect(before, "new key rejected") ?? Expect(!await f.Authenticates("Bearer " + key.Token), "revoked key accepted") ?? Expect(again is not null, "double revoke");
    }

    private static async Task<string?> EmbedValidation(IdentityFixture f, IdentityState s)
    {
        var bad = new CreateEmbedKeyCommand(s.WorkspaceId, "hello", "web", ["javascript:alert(1)", "https://ok.example.com/path"], 6000);
        var e = await Throws<ValidationException>(() => f.AsBearer("Bearer " + s.OwnerKey, m => m.Send(bad).AsTask()));
        return Expect(e is not null && e.Metadata.ContainsKey("allowed_origins") && e.Metadata.ContainsKey("rate_per_minute"), "validation fields");
    }

    private static async Task<string?> InternalOnly(IdentityFixture f, IdentityState s)
    {
        var e = await Throws<ForbiddenException>(() => f.AsBearer("Bearer " + s.OwnerKey, m => m.Send(new BootstrapInstanceCommand("z@z.z", "Z", "zz", "Z")).AsTask()));
        return Expect(e?.Reason == "IAM_INTERNAL_ONLY", $"reason {e?.Reason}");
    }

    private static async Task<string?> Rollback(IdentityFixture f, ScratchDatabase db, IdentityState s)
    {
        var before = await CountAsync(db, "SELECT count(*) FROM iam.workspaces");
        var e = await Throws<ConflictException>(() => f.AsBearer("Bearer " + s.OwnerKey, m => m.Send(new CreateWorkspaceCommand("main", "Trùng")).AsTask()));
        return Expect(e?.Reason == "IAM_SLUG_TAKEN", "no conflict") ?? Expect(await CountAsync(db, "SELECT count(*) FROM iam.workspaces") == before, "partial write");
    }

    private static async Task<long> CountAsync(ScratchDatabase db, string sql)
    {
        await using var conn = new NpgsqlConnection(db.Connection);
        await conn.OpenAsync();
        await using var cmd = new NpgsqlCommand(sql, conn);
        return (long)(await cmd.ExecuteScalarAsync())!;
    }
}
