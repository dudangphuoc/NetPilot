using System.Text.Json;
using System.Text.RegularExpressions;
using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Harness;
using Copilot.Modules.Identity.Access;
using Copilot.Modules.Runs.Persistence;
using Copilot.Modules.Runs.Recording;
using Copilot.Security;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace Copilot.Modules.Runs.Mcp;

/// <summary>MCP client sessions (C-37): a session is a run (agent "mcp:&lt;client&gt;"); each tools/call passes the
/// tool middleware and is stored as ToolCall* events. No memory state: any node serves any call.</summary>
public sealed partial class McpSessions(ToolCatalog catalog, IEnumerable<IToolMiddleware> middleware, ICurrentUser user, WorkspaceAuthorizer auth,
    IRunStore store, IServiceScopeFactory scopes, IServiceProvider services, IClock clock, Live.RunEventHub hub, McpOptions options)
{
    private readonly IToolMiddleware[] _middleware = [.. middleware.OrderBy(m => m.Order)];

    /// <summary>Session workspace: the key's own, else the requested one (read permission needed).</summary>
    public async Task<Guid?> WorkspaceAsync(Guid? requested, CancellationToken ct)
    {
        user.RequireUser();
        if (user.KeyWorkspaceId is { } bound)
            return requested is null || requested == bound ? bound : throw new ForbiddenException("MCP_WORKSPACE_KEY", "This API key belongs to another workspace");
        if (requested is { } ws) await auth.RequireAsync(ws, "workspace.read", ct);
        return requested;
    }

    public const string Closed = "mcp:closed";

    /// <summary>A new session id "&lt;run id&gt;.&lt;client&gt;"; the run is written on the first tool call, so clients
    /// that only initialize (every start, every reconnect) leave nothing behind.</summary>
    public static string NewSession(string client) => Guid.CreateVersion7() + "." + ClientName(client);

    public async Task<IReadOnlyList<AIFunction>> ToolsAsync(Guid? workspace, CancellationToken ct) =>
        [.. (await catalog.AvailableAsync(new ProviderScope(workspace, user.RequireUser()), ct)).Append(AskAgent())
            .Where(t => !ExpertTools.IsMeta(t.Name) && options.Tools.Any(p => ToolCatalog.Matches(p, t.Name)))];

    private AskAgentTool AskAgent() => _askAgent ??= new AskAgentTool(services.GetRequiredService<IAgentEngine>());

    private AskAgentTool? _askAgent;

    /// <summary>One tools/call: governance first (deny / approval needed come back as errors the model can read), then
    /// the tool with the session's scope; all of it stored as events of the session run.</summary>
    public async Task<McpToolResult> CallAsync(string sessionId, Guid? workspace, string name, string argsJson, CancellationToken ct)
    {
        var run = await SessionAsync(sessionId, workspace, create: true, ct);
        var callId = "mcp_" + Guid.CreateVersion7().ToString("N")[..16];
        await AppendAsync(run.RunId, seq => new ToolCallStarted(run.RunId, seq, clock.UtcNow, callId, name), ct);
        await AppendAsync(run.RunId, seq => new ToolCallArguments(run.RunId, seq, clock.UtcNow, callId, argsJson), ct);
        var result = await DecideAndRunAsync(run, workspace, callId, name, argsJson, ct);
        await AppendAsync(run.RunId, seq => new ToolCallCompleted(run.RunId, seq, clock.UtcNow, callId, result.Json, result.IsError), ct);
        return result;
    }

    /// <summary>MCP-06: one message of the app's own conversation (hook / notify), stored in a session keyed by the
    /// app's session id; the first question becomes the session's title in Admin Dashboard.</summary>
    public async Task RecordMessageAsync(string client, string clientSession, string role, string text, Guid? workspace, CancellationToken ct)
    {
        if (text.Length == 0 || clientSession.Length == 0) return;
        var userId = user.RequireUser();
        var name = ClientName(client);
        var key = System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes($"{userId}|{name}|{clientSession}"));
        var runId = new Guid(key.AsSpan(0, 16)).ToString();
        var run = await store.LoadAsync(runId, ct) ?? await CreateAsync(runId, name, workspace, ct, "hook:" + clientSession);
        if (run.UserId != userId.ToString() || run.WorkspaceId != workspace?.ToString()) throw Missing();
        if (role == "user" && run.Messages.Count == 0)
        {
            run.Messages.Add(new ChatMessage(ChatRole.User, text.Length > 2000 ? text[..2000] : text));
            await store.SaveAsync(run, ct);
        }
        var body = text.Length > 32_000 ? text[..32_000] : text;
        await AppendAsync(runId, seq => new ExternalMessage(runId, seq, clock.UtcNow, role, body, clientSession), ct);
    }

    /// <summary>Closes the session (DELETE /mcp); later calls with its id get 404. A session that never called a tool
    /// has no run, so there is nothing to close.</summary>
    public async Task EndAsync(string sessionId, Guid? workspace, CancellationToken ct)
    {
        if (!Guid.TryParse(sessionId.Split('.', 2)[0], out var id) || await store.LoadAsync(id.ToString(), ct) is null) return;
        var run = await SessionAsync(sessionId, workspace, create: false, ct);
        run.ExternalState = Closed;
        await store.SaveAsync(run, ct);
        await AppendAsync(run.RunId, seq => new RunFinished(run.RunId, seq, clock.UtcNow, "mcp_session_closed", 0, 0), ct);
    }

    private async Task<McpToolResult> DecideAndRunAsync(RunCheckpoint run, Guid? workspace, string callId, string name, string argsJson, CancellationToken ct)
    {
        var scope = new ProviderScope(workspace, user.RequireUser(), run.RunId);
        var tool = (await ToolsAsync(workspace, ct)).FirstOrDefault(t => t.Name == name);
        if (tool is null) return new(ToolJson.Error("TOOL_NOT_FOUND", $"Tool '{name}' is not available"), true);
        var args = ToolJson.ParseArguments(argsJson);
        var context = new ToolCallContext(run.RunId, run.Agent, run.UserId, callId, name, args.AsReadOnly(), ToolMetadata.IsSideEffect(tool), run.WorkspaceId, run.Environment);
        foreach (var m in _middleware)
            if (await m.DecideAsync(context, ct) is { Kind: not ToolDecisionKind.Allow } decision)
            {
                if (decision.Kind == ToolDecisionKind.Deny) return new(ToolJson.Error("GOV_DENIED", decision.Reason), true);
                var (approved, edited) = await WaitForApprovalAsync(run, callId, name, argsJson, decision.Rule, ct);
                if (approved is not true)
                    return approved is null
                        ? new(ToolJson.Error("GOV_APPROVAL_TIMEOUT", $"Nobody approved '{name}' within {options.ApprovalWaitSeconds} s; ask the user to approve it in Copilot Chat and try again"), true)
                        : new(ToolJson.Error("GOV_REJECTED", $"The user rejected '{name}'"), true);
                if (edited is not null) args = ToolJson.ParseArguments(edited);
                break;
            }
        var (json, isError) = await ToolInvoker.InvokeAsync(tool, args, scope, options.ToolTimeoutSeconds, ct);
        return new(json, isError);
    }

    /// <summary>MCP-03: stores a pending approval (Chat, Admin Dashboard), marks the session waiting, polls until a
    /// person decides or the wait ends (then rejected). Null = timed out; edited arguments when given.</summary>
    private async Task<(bool? Approved, string? Args)> WaitForApprovalAsync(RunCheckpoint run, string callId, string name, string argsJson, string rule, CancellationToken ct)
    {
        var approvalId = "apr_" + Guid.CreateVersion7().ToString("N");
        await using (var scope = scopes.CreateAsyncScope())
            await scope.ServiceProvider.GetRequiredService<IWriteSession>()
                .InsertApprovalAsync(approvalId, run.RunId, run.WorkspaceId is { } w ? Guid.Parse(w) : null, callId, name, argsJson, rule, clock.UtcNow, ct);
        await AppendAsync(run.RunId, seq => new ApprovalRequested(run.RunId, seq, clock.UtcNow, approvalId, callId, name, argsJson, rule), ct);
        await SetStatusAsync(run.RunId, RunStatus.Suspended, ct);
        try
        {
            var until = clock.UtcNow.AddSeconds(options.ApprovalWaitSeconds);
            while (clock.UtcNow < until)
            {
                await using (var scope = scopes.CreateAsyncScope())
                {
                    var row = await scope.ServiceProvider.GetRequiredService<IReadSession>().GetApprovalDecisionAsync(approvalId, ct);
                    if (row is { Status: not ApprovalStatus.Pending } decided)
                    {
                        var ok = decided.Status == ApprovalStatus.Approved;
                        await AppendAsync(run.RunId, seq => new ApprovalResolved(run.RunId, seq, clock.UtcNow, approvalId, ok, "user"), ct);
                        return (ok, ok ? decided.ArgsOverride : null);
                    }
                }
                await Task.Delay(TimeSpan.FromSeconds(1), ct);
            }
            await using (var scope = scopes.CreateAsyncScope())
                await scope.ServiceProvider.GetRequiredService<IWriteSession>().ExpireApprovalAsync(approvalId, clock.UtcNow, ct);
            await AppendAsync(run.RunId, seq => new ApprovalResolved(run.RunId, seq, clock.UtcNow, approvalId, false, "timeout"), ct);
            return (null, null);
        }
        finally { await SetStatusAsync(run.RunId, RunStatus.Completed, CancellationToken.None); }
    }

    private async Task SetStatusAsync(string runId, RunStatus status, CancellationToken ct)
    {
        if (await store.LoadAsync(runId, ct) is not { } run || run.Status == status) return;
        run.Status = status;
        await store.SaveAsync(run, ct);
    }

    /// <summary>The caller's open session in the request's workspace; another user's, another workspace's or a closed
    /// one reads as not found (a key limited to one workspace cannot reach a session of another).</summary>
    private async Task<RunCheckpoint> SessionAsync(string sessionId, Guid? workspace, bool create, CancellationToken ct)
    {
        var parts = sessionId.Split('.', 2);
        if (!Guid.TryParse(parts[0], out var id)) throw Missing();
        var run = await store.LoadAsync(id.ToString(), ct);
        if (run is null && create) run = await CreateAsync(id.ToString(), parts.Length > 1 ? parts[1] : "client", workspace, ct);
        return run is not null && run.Agent.StartsWith("mcp:", StringComparison.Ordinal) && run.ExternalState != Closed
            && run.UserId == user.RequireUser().ToString() && run.WorkspaceId == workspace?.ToString() ? run : throw Missing();
    }

    private async Task<RunCheckpoint> CreateAsync(string runId, string client, Guid? workspace, CancellationToken ct, string? thread = null)
    {
        var agent = "mcp:" + ClientName(client);
        var run = new RunCheckpoint
        {
            RunId = runId, ThreadId = thread ?? "mcp:" + runId, Agent = agent, UserId = user.RequireUser().ToString(), WorkspaceId = workspace?.ToString(),
            Status = RunStatus.Completed, Seq = 1,
        };
        await store.SaveAsync(run, ct);
        await AppendAsync(runId, seq => new RunStarted(runId, seq, clock.UtcNow, run.ThreadId, agent), ct);
        return run;
    }

    private static NotFoundException Missing() => new("MCP_SESSION_NOT_FOUND", "No such MCP session (closed, expired or another workspace): initialize again");

    /// <summary>Appends at the next seq; calls racing for one seq retry with the next.</summary>
    private async Task AppendAsync(string runId, Func<long, RunEvent> make, CancellationToken ct)
    {
        await using var scope = scopes.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<IWriteSession>();
        for (var attempt = 0; ; attempt++)
        {
            var e = make(await db.MaxEventSeqAsync(runId, ct) + 1);
            try
            {
                await db.InsertEventAsync(e.RunId, e.Seq, e.At, e.GetType().Name, JsonSerializer.Serialize(e, e.GetType(), RunsJson.Default), ct);
                hub.Publish(e);
                return;
            }
            catch (PostgresException x) when (x.SqlState == PostgresErrorCodes.UniqueViolation && attempt < 5) { }
        }
    }

    private static string ClientName(string client) =>
        Unsafe().Replace(client.ToLowerInvariant(), "-").Trim('-') is { Length: > 0 } s ? s[..Math.Min(s.Length, 40)] : "client";

    [GeneratedRegex("[^a-z0-9.-]+")]
    private static partial Regex Unsafe();
}
