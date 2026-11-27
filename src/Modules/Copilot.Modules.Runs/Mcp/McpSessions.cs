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
    IRunStore store, IServiceScopeFactory scopes, IClock clock, Live.RunEventHub hub, McpOptions options)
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

    public async Task<string> StartAsync(string client, Guid? workspace, CancellationToken ct)
    {
        var runId = Guid.CreateVersion7().ToString();
        var agent = "mcp:" + ClientName(client);
        await store.SaveAsync(new RunCheckpoint
        {
            RunId = runId, ThreadId = "mcp:" + runId, Agent = agent, UserId = user.RequireUser().ToString(), WorkspaceId = workspace?.ToString(),
            Status = RunStatus.Completed, Seq = 1,
        }, ct);
        await AppendAsync(runId, seq => new RunStarted(runId, seq, clock.UtcNow, "mcp:" + runId, agent), ct);
        return runId;
    }

    public async Task<IReadOnlyList<AIFunction>> ToolsAsync(Guid? workspace, CancellationToken ct) =>
        [.. (await catalog.AvailableAsync(new ProviderScope(workspace, user.RequireUser()), ct))
            .Where(t => !ExpertTools.IsMeta(t.Name) && options.Tools.Any(p => ToolCatalog.Matches(p, t.Name)))];

    /// <summary>One tools/call: governance first (deny / approval needed come back as errors the model can read), then the
    /// tool with the session's scope; all of it stored as events of the session run.</summary>
    public async Task<McpToolResult> CallAsync(string sessionId, string name, string argsJson, CancellationToken ct)
    {
        var run = await SessionAsync(sessionId, ct);
        var workspace = Guid.TryParse(run.WorkspaceId, out var ws) ? ws : (Guid?)null;
        var callId = "mcp_" + Guid.CreateVersion7().ToString("N")[..16];
        await AppendAsync(run.RunId, seq => new ToolCallStarted(run.RunId, seq, clock.UtcNow, callId, name), ct);
        await AppendAsync(run.RunId, seq => new ToolCallArguments(run.RunId, seq, clock.UtcNow, callId, argsJson), ct);
        var result = await DecideAndRunAsync(run, workspace, callId, name, argsJson, ct);
        await AppendAsync(run.RunId, seq => new ToolCallCompleted(run.RunId, seq, clock.UtcNow, callId, result.Json, result.IsError), ct);
        return result;
    }

    public async Task EndAsync(string sessionId, CancellationToken ct)
    {
        var run = await SessionAsync(sessionId, ct);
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
                return decision.Kind == ToolDecisionKind.Deny
                    ? new(ToolJson.Error("GOV_DENIED", decision.Reason), true)
                    : new(ToolJson.Error("GOV_APPROVAL_REQUIRED", $"'{name}' needs approval ({decision.Rule}); approvals from MCP clients are not supported yet"), true);
        var (json, isError) = await ToolInvoker.InvokeAsync(tool, args, scope, options.ToolTimeoutSeconds, ct);
        return new(json, isError);
    }

    /// <summary>The caller's own session; another user's id reads as not found.</summary>
    private async Task<RunCheckpoint> SessionAsync(string sessionId, CancellationToken ct)
    {
        var run = await store.LoadAsync(sessionId, ct);
        return run is not null && run.Agent.StartsWith("mcp:", StringComparison.Ordinal) && run.UserId == user.RequireUser().ToString()
            ? run : throw new NotFoundException("MCP_SESSION_NOT_FOUND", "No such MCP session");
    }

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
