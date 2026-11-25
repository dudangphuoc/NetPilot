using Copilot.Contracts.V1;
using Grpc.Core;
using Grpc.Net.Client;
using Grpc.Net.Client.Web;

namespace Copilot.Scenarios;

/// <summary>End-to-end over gRPC-Web against a running copilot-server (browser wire format).</summary>
public static class GrpcScenarios
{
    public static IEnumerable<Scenario> All(string url, string apiKey)
    {
        var channel = GrpcChannel.ForAddress(url, new GrpcChannelOptions { HttpHandler = new GrpcWebHandler(GrpcWebMode.GrpcWebText, new HttpClientHandler()), HttpVersion = new Version(1, 1) });
        var client = new IdentityService.IdentityServiceClient(channel);
        var auth = new Metadata { { "authorization", "Bearer " + apiKey } };
        yield return new("grpc_get_me_with_key", async () => (await client.GetMeAsync(new GetMeRequest(), auth)).Workspaces.Count > 0 ? null : "no workspaces");
        yield return new("grpc_anonymous_unauthenticated", async () => await Status(() => client.GetMeAsync(new GetMeRequest()).ResponseAsync) is (StatusCode.Unauthenticated, "IAM_UNAUTHENTICATED", _) ? null : "not unauthenticated");
        yield return new("grpc_validation_reports_fields", async () =>
        {
            var me = await client.GetMeAsync(new GetMeRequest(), auth);
            var bad = new CreateEmbedKeyRequest { WorkspaceId = me.Workspaces[0].WorkspaceId, Agent = "hello", Name = "x", RatePerMinute = 60 };
            bad.AllowedOrigins.Add("ftp://nope");
            var (code, reason, trailers) = await Status(() => client.CreateEmbedKeyAsync(bad, auth).ResponseAsync);
            return code == StatusCode.InvalidArgument && reason == "VALIDATION_FAILED" && trailers.Get("x-error-field-allowed-origins") is not null ? null : $"{code} {reason}";
        });
        yield return new("grpc_cookie_login_flow", () => CookieFlow(url, client, auth));
        yield return new("grpc_provider_byok_roundtrip", () => ProviderRoundTrip(channel, auth));
        yield return new("grpc_agent_and_tool_catalog", () => AgentRoundTrip(channel, client, auth));
        yield return new("grpc_governance_and_runs", () => GovernanceRoundTrip(channel, client, auth));
        yield return new("grpc_chat_turn_thread_and_resume", () => ChatRoundTrip(channel, auth));
        yield return new("grpc_maf_agent_chat", () => MafChat(channel, auth));
        yield return new("grpc_bad_uuid_is_invalid_argument", async () =>
            await Status(() => client.ListEmbedKeysAsync(new ListEmbedKeysRequest { WorkspaceId = "nope" }, auth).ResponseAsync) is (StatusCode.InvalidArgument, _, _) ? null : "not invalid argument");
    }

    /// <summary>Personal key in, hint out; test against a closed port reports PROVIDER_UNAVAILABLE; a decision without
    /// a decision key is FAILED_PRECONDITION / PROVIDER_NO_ELIGIBLE_MODEL.</summary>
    private static async Task<string?> ProviderRoundTrip(GrpcChannel channel, Metadata auth)
    {
        var providers = new ProviderService.ProviderServiceClient(channel);
        var created = await providers.CreateConnectionAsync(new CreateConnectionRequest
        {
            Owner = ConnectionOwner.User, Name = "grpc", Protocol = ProviderProtocol.Chat, Type = ProviderType.OpenaiCompatible,
            Endpoint = "http://127.0.0.1:9/v1", ApiKey = "sk-grpc-secret-8888", DefaultModel = "m",
        }, auth);
        var listed = await providers.ListConnectionsAsync(new ListConnectionsRequest(), auth);
        var mine = listed.Connections.Single(c => c.Id == created.ConnectionId);
        var test = await providers.TestConnectionAsync(new TestConnectionRequest { ConnectionId = created.ConnectionId }, auth);
        var decide = new DecideRequest { State = "x" };
        decide.Questions.Add(new DecisionQuestion { Id = "q", Kind = DecisionKind.Choice, Instructions = "?", Options = { new DecisionOption { Key = "a" } } });
        var noKey = await Status(() => providers.DecideAsync(decide, auth).ResponseAsync);
        await providers.DeleteConnectionAsync(new DeleteConnectionRequest { ConnectionId = created.ConnectionId }, auth);
        if (mine.KeyHint != "…8888" || listed.ToString().Contains("sk-grpc", StringComparison.Ordinal)) return $"hint {mine.KeyHint}";
        if (test.Ok || test.Code != "PROVIDER_UNAVAILABLE") return $"test {test.Ok} {test.Code}";
        return noKey is (StatusCode.FailedPrecondition, "PROVIDER_NO_ELIGIBLE_MODEL", _) ? null : $"decide without key: {noKey.Code} {noKey.Reason}";
    }

    /// <summary>Draft → publish → get over the wire; SSRF-guarded MCP URL is INVALID_ARGUMENT; built-in tools
    /// listed.</summary>
    private static async Task<string?> AgentRoundTrip(GrpcChannel channel, IdentityService.IdentityServiceClient identity, Metadata auth)
    {
        var ws = (await identity.GetMeAsync(new GetMeRequest(), auth)).Workspaces[0].WorkspaceId;
        var agents = new AgentService.AgentServiceClient(channel);
        var tools = new ToolService.ToolServiceClient(channel);
        var key = "grpc-" + Guid.NewGuid().ToString("N")[..8];
        var spec = new AgentSpec { Instructions = "Bạn là {{agent}}.", VariablesJson = """{"team":"x"}""", Tier = "standard" };
        spec.Tools.Add("get_*");
        var draft = await agents.SaveDraftAsync(new SaveDraftRequest { WorkspaceId = ws, Key = key, Name = "gRPC", Spec = spec }, auth);
        var published = await agents.PublishAsync(new PublishRequest { WorkspaceId = ws, Key = key }, auth);
        var got = await agents.GetAgentAsync(new GetAgentRequest { WorkspaceId = ws, Ref = key }, auth);
        var listed = await tools.ListToolsAsync(new ListToolsRequest { WorkspaceId = ws }, auth);
        var ssrf = await Status(() => tools.AddMcpServerAsync(new AddMcpServerRequest { WorkspaceId = ws, Name = "meta", Url = "http://169.254.169.254/" }, auth).ResponseAsync);
        if (draft.Version != 1 || published.Version != 1 || got.State != "published" || got.Spec.Tools[0] != "get_*") return $"agent v{draft.Version}/{published.Version} {got.State}";
        if (!listed.Tools.Any(t => t.Name == "get_weather" && t.Source == "builtin")) return "built-in tools missing";
        return ssrf is (StatusCode.InvalidArgument, "VALIDATION_FAILED", _) ? null : $"ssrf: {ssrf.Code}";
    }

    /// <summary>Policy set + dry run, governance view, run list, unknown run → NOT_FOUND over the wire.</summary>
    private static async Task<string?> GovernanceRoundTrip(GrpcChannel channel, IdentityService.IdentityServiceClient identity, Metadata auth)
    {
        var ws = (await identity.GetMeAsync(new GetMeRequest(), auth)).Workspaces[0].WorkspaceId;
        var gov = new GovernanceService.GovernanceServiceClient(channel);
        var runs = new RunService.RunServiceClient(channel);
        await gov.SetPolicyAsync(new SetPolicyRequest { WorkspaceId = ws, Yaml = "name: grpc\nrules:\n  - name: no-rm\n    condition: \"tool_name == 'rm'\"\n    action: deny\n" }, auth);
        var verdict = await gov.EvaluatePolicyAsync(new EvaluatePolicyRequest { WorkspaceId = ws, Tool = "rm", Agent = "x" }, auth);
        var view = await gov.GetGovernanceAsync(new GetGovernanceRequest { WorkspaceId = ws }, auth);
        await runs.ListRunsAsync(new ListRunsRequest { WorkspaceId = ws }, auth);
        var missing = await Status(() => runs.GetRunAsync(new GetRunRequest { RunId = "nope" }, auth).ResponseAsync);
        var queue = await runs.ListApprovalsAsync(new ListApprovalsRequest { WorkspaceId = ws }, auth);
        var badStatus = await Status(() => runs.ListApprovalsAsync(new ListApprovalsRequest { WorkspaceId = ws, Status = "maybe" }, auth).ResponseAsync);
        var members = await new IdentityService.IdentityServiceClient(channel).ListMembersAsync(new ListMembersRequest { WorkspaceId = ws }, auth);
        if (queue.Approvals.Any(a => a.Status != "pending") || badStatus.Code != StatusCode.InvalidArgument) return "ListApprovals";
        if (!members.Members.Any(m => m.Role == "owner")) return "ListMembers has no owner";
        if (verdict.Action != "deny" || verdict.Rule != "no-rm") return $"verdict {verdict.Action} {verdict.Rule}";
        if (view.PolicyVersion < 1 || view.WorkspaceKilled) return "governance view";
        return missing is (StatusCode.NotFound, "RUN_NOT_FOUND", _) ? null : $"missing run: {missing.Code}";
    }

    /// <summary>Stream: turn ids first, then events to an end (answer or provider error if no model is running);
    /// Resume replays the same run; the thread is listed; anonymous chat is UNAUTHENTICATED.</summary>
    private static async Task<string?> ChatRoundTrip(GrpcChannel channel, Metadata auth)
    {
        var chat = new ChatService.ChatServiceClient(channel);
        var threads = new ThreadService.ThreadServiceClient(channel);
        var request = new StreamRequest { Agent = "hello" };
        request.Messages.Add(new ChatMessage { Role = "user", Text = "Xin chào từ kịch bản gRPC" });
        var items = new List<StreamResponse>();
        using (var call = chat.Stream(request, auth))
            while (await call.ResponseStream.MoveNext(CancellationToken.None)) items.Add(call.ResponseStream.Current);
        var turn = items.FirstOrDefault()?.Turn;
        var last = items.LastOrDefault()?.Event;
        if (turn is null || last is null || last.KindCase is not (AgentEvent.KindOneofCase.RunFinished or AgentEvent.KindOneofCase.RunError))
            return $"stream: {items.Count} items, last {last?.KindCase}";
        var replay = new List<AgentEvent>();
        using (var call = chat.Resume(new ResumeRequest { RunId = turn.RunId, AfterSeq = 1 }, auth))
            while (await call.ResponseStream.MoveNext(CancellationToken.None)) replay.Add(call.ResponseStream.Current.Event);
        var listed = await threads.ListThreadsAsync(new ListThreadsRequest(), auth);
        var anonymous = await Status(async () =>
        {
            using var call = chat.Stream(request);
            await call.ResponseStream.MoveNext(CancellationToken.None);
        });
        if (replay.Count != items.Count - 2 || replay[0].Seq != 2) return $"resume replayed {replay.Count} of {items.Count - 1} events";
        if (listed.Threads.All(t => t.Id != turn.ThreadId)) return "thread not listed";
        return anonymous is (StatusCode.Unauthenticated, _, _) ? null : $"anonymous chat: {anonymous.Code}";
    }

    /// <summary>The server's sample MAF agent answers over the same chat channel (answer, or a provider error event when
    /// no model is running — either way the MAF path ran end to end).</summary>
    private static async Task<string?> MafChat(GrpcChannel channel, Metadata auth)
    {
        var chat = new ChatService.ChatServiceClient(channel);
        var request = new StreamRequest { Agent = "maf-hello" };
        request.Messages.Add(new ChatMessage { Role = "user", Text = "Bây giờ là mấy giờ UTC?" });
        var events = new List<AgentEvent>();
        using (var call = chat.Stream(request, auth))
            while (await call.ResponseStream.MoveNext(CancellationToken.None)) if (call.ResponseStream.Current.Event is { } e) events.Add(e);
        var last = events.LastOrDefault();
        return last?.KindCase is AgentEvent.KindOneofCase.RunFinished or AgentEvent.KindOneofCase.RunError && events[0].RunStarted?.Agent == "maf-hello"
            ? null : $"maf stream: {string.Join(",", events.Select(e => e.KindCase))}";
    }

    private static async Task<string?> CookieFlow(string url, IdentityService.IdentityServiceClient admin, Metadata adminAuth)
    {
        var email = $"cookie-{Guid.CreateVersion7():N}@copilot.local";
        await admin.CreateUserAsync(new CreateUserRequest { Email = email, Name = "Cookie", InitialPassword = "mat-khau-dung-123" }, adminAuth);
        var cookies = new System.Net.CookieContainer();
        var channel = GrpcChannel.ForAddress(url, new GrpcChannelOptions
        {
            HttpHandler = new GrpcWebHandler(GrpcWebMode.GrpcWebText, new HttpClientHandler { CookieContainer = cookies, UseCookies = true }), HttpVersion = new Version(1, 1),
        });
        var auth = new AuthService.AuthServiceClient(channel);
        var identity = new IdentityService.IdentityServiceClient(channel);
        await auth.LoginAsync(new LoginRequest { Email = email, Password = "mat-khau-dung-123" });
        var cookie = cookies.GetCookies(new Uri(url))["copilot_session"];
        var me = await identity.GetMeAsync(new GetMeRequest());
        var foreign = await Status(() => identity.GetMeAsync(new GetMeRequest(), new Metadata { { "origin", "https://evil.example" } }).ResponseAsync);
        var wrong = await Status(() => auth.LoginAsync(new LoginRequest { Email = email, Password = "sai" }).ResponseAsync);
        await auth.LogoutAsync(new LogoutRequest());
        var after = await Status(() => identity.GetMeAsync(new GetMeRequest()).ResponseAsync);
        if (cookie is null || !cookie.HttpOnly) return "cookie missing or not HttpOnly";
        if (me.Email != email) return "GetMe via cookie failed";
        if (foreign.Code != StatusCode.Unauthenticated) return $"cross-origin cookie accepted: {foreign.Code}";
        if (wrong is not (StatusCode.Unauthenticated, "IAM_INVALID_CREDENTIALS", _)) return $"wrong password: {wrong.Code} {wrong.Reason}";
        return after.Code == StatusCode.Unauthenticated ? null : $"after logout: {after.Code}";
    }

    private static async Task<(StatusCode Code, string Reason, Metadata Trailers)> Status(Func<Task> call)
    {
        try { await call(); return (StatusCode.OK, "", []); }
        catch (RpcException e) { return (e.StatusCode, e.Trailers.GetValue("x-error-reason") ?? "", e.Trailers); }
    }
}
