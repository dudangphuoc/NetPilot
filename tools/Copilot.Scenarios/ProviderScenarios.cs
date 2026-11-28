using System.Security.Cryptography;
using System.Text;
using Copilot.Cqrs;
using Copilot.Harness;
using Copilot.Modules.Providers.Connections;
using Copilot.Modules.Providers.Persistence;
using Copilot.Security;
using Npgsql;

namespace Copilot.Scenarios;

/// <summary>P1 1.3 providers + BYOK on a real PostgreSQL with stub provider endpoints (no network).</summary>
public static partial class ProviderScenarios
{
    private const string OpenAi = "https://openai.test/v1";

    public static IEnumerable<Scenario> All(ScratchDatabase db)
    {
        var f = new ProvidersFixture(db);
        var s = new ProviderState();
        yield return new("providers_seed_users_and_workspaces", async () => { await f.SeedAsync(); return null; });
        yield return new("think_tags_become_reasoning", ThinkTags);
        yield return new("deepseek_reasoning_round_trip", DeepSeekRoundTrip);
        yield return new("secretbox_tamper_and_owner_binding", () => Task.FromResult(SecretBoxChecks()));
        yield return new("connection_permissions", () => Permissions(f, s));
        yield return new("key_sealed_at_rest_hint_only", () => SealedAtRest(f, db, s));
        yield return new("byok_resolution_user_workspace_instance", () => Resolution(f));
        yield return new("byok_policy_user_keys_and_instance_fallback", () => Policy(f));
        yield return new("rotate_key_applies_next_call", () => Rotate(f, s));
        yield return new("revoked_key_is_key_invalid_no_fallback", () => Revoked(f, s));
        yield return new("outage_falls_back_and_opens_circuit", () => Outage(f));
        yield return new("rpm_limit_moves_to_next_key", () => RpmLimit(f, s));
        yield return new("usage_recorded_to_key_owner", () => Usage(f, s));
        yield return new("model_price_costs_each_call", () => Price(f, s));
        yield return new("test_connection_reports_codes", () => TestConnection(f, s));
        foreach (var scenario in ProtocolScenarios(f, s)) yield return scenario;
        yield return new("connector_github_device_flow_and_chat", () => ConnectorDeviceFlow(f));
        yield return new("connection_transfer_between_scopes", () => Transfer(f));
    }

    /// <summary>C-49: a connection moves personal → workspace → instance → personal; each step needs the right to
    /// manage it where it is and to create it where it goes, and visibility follows the new owner.</summary>
    private static async Task<string?> Transfer(ProvidersFixture f)
    {
        var id = await Create(f, f.Admin, OwnerKind.User, null, "sk-move-7777");
        bool Sees(List<ConnectionRow> list) => list.Any(c => c.Id == id);
        Task<bool> Move(Guid who, OwnerKind owner, Guid? ws) => f.As(who, m => m.Send(new TransferConnectionCommand(id, owner, ws)).AsTask());
        var stranger = await Throws<NotFoundException>(() => Move(f.Bob, OwnerKind.User, null));
        await Move(f.Admin, OwnerKind.Workspace, f.Workspace);
        var bobWorkspace = Sees(await f.As(f.Bob, m => m.Query(new ListConnectionsQuery(f.Workspace)).AsTask()));
        var viewerTakes = await Throws<ForbiddenException>(() => Move(f.Bob, OwnerKind.User, null));
        await Move(f.Admin, OwnerKind.Instance, null);
        var bobInstance = Sees(await f.As(f.Bob, m => m.Query(new ListConnectionsQuery(f.Strict)).AsTask()));
        await Move(f.Admin, OwnerKind.User, null);
        var bobAfter = Sees(await f.As(f.Bob, m => m.Query(new ListConnectionsQuery(f.Workspace)).AsTask()));
        var adminAfter = (await f.As(f.Admin, m => m.Query(new ListConnectionsQuery(null)).AsTask())).Single(c => c.Id == id);
        await f.As(f.Admin, m => m.Send(new DeleteConnectionCommand(id)).AsTask());
        return Expect(stranger?.Reason == "PROVIDER_CONNECTION_NOT_FOUND", "another user moved someone's personal key")
            ?? Expect(bobWorkspace, "workspace member does not see the shared key")
            ?? Expect(viewerTakes is not null, "a viewer took a workspace key for themselves")
            ?? Expect(bobInstance, "instance key not visible")
            ?? Expect(!bobAfter && adminAfter is { OwnerKind: OwnerKind.User, KeyHint: "…7777" } && adminAfter.UserId == f.Admin, "back to personal");
    }

    private static Task<Guid> Create(ProvidersFixture f, Guid who, OwnerKind owner, Guid? ws, string key, ProviderProtocol protocol = ProviderProtocol.Chat,
        ProviderType type = ProviderType.OpenAiCompatible, string endpoint = OpenAi, string model = "m") =>
        f.As(who, m => m.Send(new CreateConnectionCommand(owner, ws, $"{owner} {key[^4..]}", protocol, type, endpoint, key, model)).AsTask());

    private static string? SecretBoxChecks()
    {
        var box = new SecretBox(new Dictionary<int, byte[]> { [1] = RandomNumberGenerator.GetBytes(32) });
        var owner = Guid.CreateVersion7();
        var sealedKey = box.Seal("sk-secret", owner);
        var roundTrip = box.Open(sealedKey, 1, owner) == "sk-secret";
        var tampered = (byte[])sealedKey.Clone();
        tampered[^1] ^= 1;
        bool Fails(Func<string> open) { try { open(); return false; } catch (CryptographicException) { return true; } }
        var rotated = new SecretBox(new Dictionary<int, byte[]> { [1] = RandomNumberGenerator.GetBytes(32), [2] = RandomNumberGenerator.GetBytes(32) });
        return Expect(roundTrip, "round trip") ?? Expect(Fails(() => box.Open(tampered, 1, owner)), "tampered secret opened")
            ?? Expect(Fails(() => box.Open(sealedKey, 1, Guid.CreateVersion7())), "secret opened for another row")
            ?? Expect(rotated.CurrentVersion == 2, "highest version must encrypt");
    }

    private static async Task<string?> Permissions(ProvidersFixture f, ProviderState s)
    {
        var bobWorkspace = await Throws<ForbiddenException>(() => Create(f, f.Bob, OwnerKind.Workspace, f.Workspace, "sk-bob-ws-5555"));
        var bobInstance = await Throws<ForbiddenException>(() => Create(f, f.Bob, OwnerKind.Instance, null, "sk-bob-in-5555"));
        var mismatch = await Throws<ValidationException>(() => Create(f, f.Alice, OwnerKind.User, null, "sk-x-12345678", ProviderProtocol.Decision));
        s.Instance = await Create(f, f.Admin, OwnerKind.Instance, null, "sk-instance-0000");
        s.WorkspaceKey = await Create(f, f.Admin, OwnerKind.Workspace, f.Workspace, "sk-workspace-2222");
        s.AliceKey = await Create(f, f.Alice, OwnerKind.User, null, "sk-alice-1111");
        s.BobKey = await Create(f, f.Bob, OwnerKind.User, null, "sk-bob-3333");
        var aliceOnBob = await Throws<NotFoundException>(() => f.As(f.Alice, m => m.Send(new RotateConnectionKeyCommand(s.BobKey, "sk-stolen-0000")).AsTask()));
        var bobSees = await f.As(f.Bob, m => m.Query(new ListConnectionsQuery(f.Workspace)).AsTask());
        return Expect(bobWorkspace?.Reason == "IAM_PERMISSION_DENIED", "viewer created a workspace key")
            ?? Expect(bobInstance?.Reason == "PROVIDER_FORBIDDEN", "non-admin created an instance key")
            ?? Expect(mismatch is not null, "decision protocol with an OpenAI type accepted")
            ?? Expect(aliceOnBob?.Reason == "PROVIDER_CONNECTION_NOT_FOUND", "alice reached bob's personal key")
            ?? Expect(bobSees.Count == 3 && bobSees.All(c => c.Id != s.AliceKey), $"bob sees {bobSees.Count} connections (own + workspace + instance)");
    }

    private static async Task<string?> SealedAtRest(ProvidersFixture f, ScratchDatabase db, ProviderState s)
    {
        await using var conn = new NpgsqlConnection(db.Connection);
        await conn.OpenAsync();
        await using var cmd = new NpgsqlCommand("SELECT secret, key_hint FROM llm.connections WHERE id = @id", conn);
        cmd.Parameters.AddWithValue("id", s.AliceKey);
        await using var r = await cmd.ExecuteReaderAsync();
        await r.ReadAsync();
        var secret = (byte[])r[0];
        var plain = Encoding.UTF8.GetBytes("sk-alice-1111");
        var leaks = secret.AsSpan().IndexOf(plain) >= 0;
        var listed = await f.As(f.Alice, m => m.Query(new ListConnectionsQuery(null)).AsTask());
        return Expect(!leaks, "plaintext key in llm.connections.secret") ?? Expect(r.GetString(1) == "…1111", $"hint {r.GetString(1)}")
            ?? Expect(listed.Single(c => c.Id == s.AliceKey).KeyHint == "…1111", "list must show the hint")
            ?? Expect(!listed.ToString()!.Contains("sk-alice", StringComparison.Ordinal), "list leaked the key");
    }

    private static async Task<string?> Resolution(ProvidersFixture f)
    {
        var alice = await f.AskAsync(f.Workspace, f.Alice);
        var outsider = await f.AskAsync(null, Guid.CreateVersion7());
        var bobNoWs = await f.AskAsync(null, f.Bob);
        var anonymous = await f.AskAsync(null, null);
        return Expect(alice == "key=1111", $"alice in workspace used {alice}") ?? Expect(bobNoWs == "key=3333", $"bob personal used {bobNoWs}")
            ?? Expect(outsider == "key=0000", $"user without keys used {outsider}") ?? Expect(anonymous == "key=0000", $"anonymous used {anonymous}");
    }

    private static async Task<string?> Policy(ProvidersFixture f)
    {
        await f.As(f.Admin, m => m.Send(new SetByokPolicyCommand(f.Workspace, false, true)).AsTask());
        var aliceNoUserKeys = await f.AskAsync(f.Workspace, f.Alice);
        await f.As(f.Admin, m => m.Send(new SetByokPolicyCommand(f.Workspace, true, true)).AsTask());
        await f.As(f.Admin, m => m.Send(new SetByokPolicyCommand(f.Strict, false, false)).AsTask());
        var strict = await Throws<ProviderException>(() => f.AskAsync(f.Strict, f.Bob));
        var viewerPolicy = await Throws<ForbiddenException>(() => f.As(f.Bob, m => m.Send(new SetByokPolicyCommand(f.Workspace, true, true)).AsTask()));
        return Expect(aliceNoUserKeys == "key=2222", $"policy without user keys used {aliceNoUserKeys}")
            ?? Expect(strict?.Code == ProviderCodes.NoEligibleModel, $"strict workspace: {strict?.Code}")
            ?? Expect(viewerPolicy is not null, "viewer changed the policy");
    }

    private static async Task<string?> Rotate(ProvidersFixture f, ProviderState s)
    {
        var before = await f.AskAsync(f.Workspace, f.Alice);
        await f.As(f.Alice, m => m.Send(new RotateConnectionKeyCommand(s.AliceKey, "sk-alice-9999")).AsTask());
        var after = await f.AskAsync(f.Workspace, f.Alice);
        return Expect(before == "key=1111" && after == "key=9999", $"{before} → {after}");
    }

    private static async Task<string?> Revoked(ProvidersFixture f, ProviderState s)
    {
        await f.As(f.Alice, m => m.Send(new RotateConnectionKeyCommand(s.AliceKey, "sk-alice-revoked")).AsTask());
        var workspaceCalls = f.Stub.CountKey("sk-workspace-2222");
        var e = await Throws<ProviderException>(() => f.AskAsync(f.Workspace, f.Alice));
        var bob = await f.AskAsync(f.Workspace, f.Bob);
        await f.As(f.Alice, m => m.Send(new RotateConnectionKeyCommand(s.AliceKey, "sk-alice-1111")).AsTask());
        return Expect(e?.Code == ProviderCodes.KeyInvalid, $"revoked key: {e?.Code}")
            ?? Expect(f.Stub.CountKey("sk-workspace-2222") == workspaceCalls, "a bad personal key must not silently fall back to the workspace key")
            ?? Expect(bob == "key=3333", $"bob affected: {bob}");
    }

    private static async Task<string?> Outage(ProvidersFixture f)
    {
        var down = await Create(f, f.Admin, OwnerKind.Workspace, f.Strict, "sk-strict-down");
        await f.As(f.Admin, m => m.Send(new SetByokPolicyCommand(f.Strict, false, true)).AsTask());
        var answers = new List<string>();
        for (var i = 0; i < 7; i++) answers.Add(await f.AskAsync(f.Strict, f.Bob));
        var downCalls = f.Stub.CountKey("sk-strict-down");
        await f.As(f.Admin, m => m.Send(new DeleteConnectionCommand(down)).AsTask());
        return Expect(answers.All(a => a == "key=0000"), $"fallback answers: {string.Join(",", answers)}")
            ?? Expect(downCalls == 5, $"circuit should stop calls after 5 failures, saw {downCalls}");
    }

    private static async Task<string?> RpmLimit(ProvidersFixture f, ProviderState s)
    {
        await f.As(f.Alice, m => m.Send(new UpsertModelCommand(s.AliceKey, "m", "standard", null, 2, true)).AsTask());
        var answers = new List<string>();
        for (var i = 0; i < 3; i++) answers.Add(await f.AskAsync(f.Workspace, f.Alice));
        await f.As(f.Alice, m => m.Send(new UpsertModelCommand(s.AliceKey, "m", "standard", null, null, true)).AsTask());
        return Expect(answers.SequenceEqual(["key=1111", "key=1111", "key=2222"]), string.Join(",", answers));
    }

    private static async Task<string?> Usage(ProvidersFixture f, ProviderState s)
    {
        var alice = await f.As(f.Alice, m => m.Query(new ListUsageQuery(s.AliceKey, DateTimeOffset.MinValue)).AsTask());
        var bobDenied = await Throws<NotFoundException>(() => f.As(f.Bob, m => m.Query(new ListUsageQuery(s.AliceKey, DateTimeOffset.MinValue)).AsTask()));
        var requests = alice.Sum(u => u.Requests);
        return Expect(requests >= 5, $"alice key requests {requests}") ?? Expect(alice.Sum(u => u.Errors) >= 1, "revoked call not counted as error")
            ?? Expect(alice.Sum(u => u.InputTokens) >= 40 && alice.Sum(u => u.OutputTokens) >= 12, "tokens not recorded")
            ?? Expect(bobDenied is not null, "bob read alice's usage");
    }

    /// <summary>C-34: a priced model turns the call's usage (10 in, 3 out) into micro-USD; no price, no cost.</summary>
    private static async Task<string?> Price(ProvidersFixture f, ProviderState s)
    {
        var negative = await Throws<ValidationException>(() => f.As(f.Alice, m => m.Send(new UpsertModelCommand(s.AliceKey, "m", "standard", null, null, true, -1m, 1m)).AsTask()));
        await f.As(f.Alice, m => m.Send(new UpsertModelCommand(s.AliceKey, "m", "standard", null, null, true, 2.5m, 10m)).AsTask());
        var priced = await f.AskFullAsync(f.Workspace, f.Alice);
        await f.As(f.Alice, m => m.Send(new UpsertModelCommand(s.AliceKey, "m", "standard", null, null, true)).AsTask());
        var free = await f.AskFullAsync(f.Workspace, f.Alice);
        var cost = priced.Usage?.AdditionalCounts?.GetValueOrDefault(UsageCounts.CostMicros);
        return Expect(negative is not null, "a negative price was accepted")
            ?? Expect(cost == 55, $"10 × 2.5 + 3 × 10 = 55 micro-USD, got {cost}")
            ?? Expect(free.Usage?.AdditionalCounts?.ContainsKey(UsageCounts.CostMicros) != true, "a model without a price must not report a cost");
    }

    private static async Task<string?> TestConnection(ProvidersFixture f, ProviderState s)
    {
        var ok = await f.As(f.Alice, m => m.Query(new TestConnectionQuery(s.AliceKey)).AsTask());
        var broken = await Create(f, f.Alice, OwnerKind.User, null, "sk-broken-revoked");
        var bad = await f.As(f.Alice, m => m.Query(new TestConnectionQuery(broken)).AsTask());
        var unreachable = await Create(f, f.Alice, OwnerKind.User, null, "sk-nowhere-7777", endpoint: "https://nowhere.test/v1");
        var gone = await f.As(f.Alice, m => m.Query(new TestConnectionQuery(unreachable)).AsTask());
        await f.As(f.Alice, m => m.Send(new DeleteConnectionCommand(broken)).AsTask());
        await f.As(f.Alice, m => m.Send(new DeleteConnectionCommand(unreachable)).AsTask());
        return Expect(ok.Ok, $"good key: {ok.Code} {ok.Message}") ?? Expect(!bad.Ok && bad.Code == ProviderCodes.KeyInvalid, $"bad key: {bad.Code}")
            ?? Expect(!gone.Ok && gone.Code == ProviderCodes.ModelNotFound, $"404 endpoint: {gone.Code}");
    }

    private static string? Expect(bool condition, string message) => condition ? null : message;

    private static async Task<T?> Throws<T>(Func<Task> body) where T : Exception
    {
        try { await body(); return null; }
        catch (T e) { return e; }
    }
}
