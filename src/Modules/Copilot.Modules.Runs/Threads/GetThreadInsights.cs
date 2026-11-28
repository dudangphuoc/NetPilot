using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Harness;
using Copilot.Modules.Runs.Live;
using Copilot.Modules.Runs.Persistence;

namespace Copilot.Modules.Runs.Threads;

/// <summary>Usage per turn, reasoning and tool calls kept after the answer, compactions and context windows of one of
/// the caller's threads.</summary>
[Access(AccessKind.Authenticated)]
public sealed record GetThreadInsightsQuery(Guid ThreadId) : IQuery<ThreadInsights>;

/// <summary>Handles <see cref="GetThreadInsightsQuery"/>.</summary>
public sealed class GetThreadInsightsQueryHandler(IReadSession db, ThreadAccess access, ContextWindows windows) : IQueryHandler<GetThreadInsightsQuery, ThreadInsights>
{
    private const int MaxReasoning = 20_000, MaxPart = 4_000;

    public async ValueTask<ThreadInsights> Handle(GetThreadInsightsQuery q, CancellationToken ct)
    {
        await access.RequireOwnAsync(q.ThreadId, ct);
        var stats = await db.ThreadRunStatsAsync(q.ThreadId, ct);
        var activity = (await db.ThreadActivityAsync(q.ThreadId, ct)).GroupBy(a => a.RunId).ToDictionary(g => g.Key, g => g.ToList());
        var runs = stats.Select(s =>
        {
            var (reasoning, tools, nodes) = Fold(activity.GetValueOrDefault(s.RunId) ?? []);
            return new RunInsight(s, windows.For(s.Model), reasoning, tools, nodes);
        }).ToList();
        return new ThreadInsights(runs, await db.ListCompactionsAsync(q.ThreadId, ct), windows.AutoCompactPercent, windows.Default);
    }

    private static (string, List<ToolActivity>, List<NodeActivity>) Fold(List<ActivityRow> rows)
    {
        var nodes = new List<NodeActivity>();
        var reasoning = new System.Text.StringBuilder();
        var tools = new List<(string CallId, string Tool, System.Text.StringBuilder Args, string Result, bool IsError, bool Done, string Approval)>();
        var approvals = new Dictionary<string, string>();
        int Find(string id) => tools.FindIndex(t => t.CallId == id);
        foreach (var row in rows)
        {
            switch (RunEventCodec.Decode(row.Type, row.Payload))
            {
                case ReasoningDelta r when reasoning.Length < MaxReasoning: reasoning.Append(r.Delta); break;
                case ToolCallStarted s when Find(s.CallId) < 0: tools.Add((s.CallId, s.Tool, new(), "", false, false, "")); break;
                case ToolCallArguments a when Find(a.CallId) is var i and >= 0 && tools[i].Args.Length < MaxPart: tools[i].Args.Append(a.ArgsJson); break;
                case ToolCallCompleted c when Find(c.CallId) is var i and >= 0: tools[i] = tools[i] with { Result = Cap(c.ResultJson), IsError = c.IsError, Done = true }; break;
                case ApprovalRequested p when Find(p.CallId) is var i and >= 0:
                    approvals[p.ApprovalId] = p.CallId;
                    tools[i] = tools[i] with { Approval = "pending" };
                    break;
                case ApprovalResolved v when approvals.TryGetValue(v.ApprovalId, out var call) && Find(call) is var i and >= 0:
                    tools[i] = tools[i] with { Approval = v.Approved ? "approved" : "rejected" };
                    break;
                case NodeEntered n: nodes.Add(new NodeActivity(n.Node, Cap(n.Detail), "", 0)); break;
                case NodeExited x when nodes.FindLastIndex(n => n.Node == x.Node && n.Outcome == "") is var i and >= 0:
                    nodes[i] = nodes[i] with { Outcome = x.Outcome, DurationMs = x.DurationMs };
                    break;
            }
        }
        var text = reasoning.Length > MaxReasoning ? reasoning.ToString(0, MaxReasoning) + "…" : reasoning.ToString();
        return (text, [.. tools.Select(t => new ToolActivity(t.CallId, t.Tool, Cap(t.Args.ToString()), t.Result, t.IsError, t.Done, t.Approval))], nodes);
    }

    private static string Cap(string s) => s.Length > MaxPart ? s[..MaxPart] + "…" : s;
}
