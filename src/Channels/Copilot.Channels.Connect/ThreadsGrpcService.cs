using Copilot.Cqrs;
using Copilot.Modules.Runs.Persistence;
using Copilot.Modules.Runs.Threads;
using Google.Protobuf.WellKnownTypes;
using Grpc.Core;
using V1 = Copilot.Contracts.V1;

namespace Copilot.Channels.Connect;

/// <summary>ThreadService: maps proto messages to thread commands/queries (no logic here).</summary>
public sealed class ThreadsGrpcService(IMediator mediator) : V1.ThreadService.ThreadServiceBase
{
    public override async Task<V1.ListThreadsResponse> ListThreads(V1.ListThreadsRequest r, ServerCallContext context)
    {
        var rows = await mediator.Query(new ListThreadsQuery(ProtoIds.ParseOptional(r.WorkspaceId, "workspace_id"), r.Search, r.Limit > 0 ? r.Limit : 50), context.CancellationToken);
        var response = new V1.ListThreadsResponse();
        response.Threads.AddRange(rows.Select(ToProto));
        return response;
    }

    public override async Task<V1.GetThreadResponse> GetThread(V1.GetThreadRequest r, ServerCallContext context)
    {
        var detail = await mediator.Query(new GetThreadQuery(ProtoIds.Parse(r.ThreadId, "thread_id")), context.CancellationToken);
        var response = new V1.GetThreadResponse { Thread = ToProto(detail.Thread) };
        response.Messages.AddRange(detail.Messages.Select(m => new V1.ThreadMessage
        {
            Id = m.Id.ToString(), ParentId = m.ParentId?.ToString() ?? "", Role = m.Role, Text = m.Text, RunId = m.RunId ?? "", CreatedAt = Timestamp.FromDateTimeOffset(m.CreatedAt),
        }));
        return response;
    }

    public override async Task<V1.UpdateThreadResponse> UpdateThread(V1.UpdateThreadRequest r, ServerCallContext context)
    {
        await mediator.Send(new UpdateThreadCommand(ProtoIds.Parse(r.ThreadId, "thread_id"), r.HasTitle ? r.Title : null, r.HasPinned ? r.Pinned : null, false), context.CancellationToken);
        return new();
    }

    public override async Task<V1.DeleteThreadResponse> DeleteThread(V1.DeleteThreadRequest r, ServerCallContext context)
    {
        await mediator.Send(new UpdateThreadCommand(ProtoIds.Parse(r.ThreadId, "thread_id"), null, null, true), context.CancellationToken);
        return new();
    }

    public override async Task<V1.RateMessageResponse> RateMessage(V1.RateMessageRequest r, ServerCallContext context)
    {
        await mediator.Send(new RateMessageCommand(ProtoIds.Parse(r.MessageId, "message_id"), r.Rating, r.Reason), context.CancellationToken);
        return new V1.RateMessageResponse();
    }

    public override async Task<V1.GetThreadInsightsResponse> GetThreadInsights(V1.GetThreadInsightsRequest r, ServerCallContext context)
    {
        var insights = await mediator.Query(new GetThreadInsightsQuery(ProtoIds.Parse(r.ThreadId, "thread_id")), context.CancellationToken);
        var response = new V1.GetThreadInsightsResponse { AutoCompactPercent = insights.AutoCompactPercent, DefaultContextWindow = insights.DefaultContextWindow };
        response.Runs.AddRange(insights.Runs.Select(ToProto));
        response.Compactions.AddRange(insights.Compactions.Select(c => new V1.Compaction
        {
            Id = c.Id.ToString(), UptoMessageId = c.UptoMessageId.ToString(), Trigger = c.Trigger, Status = c.Status, Summary = c.Summary, Messages = c.Messages,
            TokensBefore = c.TokensBefore, TokensAfter = c.TokensAfter, Model = c.Model, Error = c.Error, CreatedAt = Timestamp.FromDateTimeOffset(c.CreatedAt),
        }));
        return response;
    }

    public override async Task<V1.CompactThreadResponse> CompactThread(V1.CompactThreadRequest r, ServerCallContext context)
    {
        var id = await mediator.Send(new CompactThreadCommand(ProtoIds.Parse(r.ThreadId, "thread_id"), ProtoIds.ParseOptional(r.MessageId, "message_id"), r.Instructions),
            context.CancellationToken);
        return new V1.CompactThreadResponse { CompactionId = id.ToString() };
    }

    private static V1.RunInsight ToProto(RunInsight i)
    {
        var s = i.Stats;
        var run = new V1.RunInsight
        {
            RunId = s.RunId, Status = s.Status, Model = s.Model, InputTokens = s.InputTokens, OutputTokens = s.OutputTokens, Calls = s.Calls, DurationMs = s.DurationMs,
            ToolCalls = s.ToolCalls, LastInputTokens = s.LastInputTokens, LastOutputTokens = s.LastOutputTokens, SystemChars = s.SystemChars, SummaryChars = s.SummaryChars,
            ToolChars = s.ToolChars, MessageChars = s.MessageChars, ContextWindow = i.ContextWindow, Reasoning = i.Reasoning,
            CreatedAt = Timestamp.FromDateTimeOffset(s.CreatedAt), UpdatedAt = Timestamp.FromDateTimeOffset(s.UpdatedAt), CostMicros = s.CostMicros,
        };
        run.Tools.AddRange(i.Tools.Select(t => new V1.ToolActivity
        {
            CallId = t.CallId, Tool = t.Tool, ArgsJson = t.Args, ResultJson = t.Result, IsError = t.IsError, Done = t.Done, Approval = t.Approval,
        }));
        run.Nodes.AddRange(i.Nodes.Select(n => new V1.RunNode { Node = n.Node, Detail = n.Detail, Outcome = n.Outcome, DurationMs = n.DurationMs }));
        return run;
    }

    private static V1.Thread ToProto(ThreadRow t) => new()
    {
        Id = t.Id.ToString(), WorkspaceId = t.WorkspaceId?.ToString() ?? "", Agent = t.Agent, Title = t.Title, Pinned = t.Pinned,
        CreatedAt = Timestamp.FromDateTimeOffset(t.CreatedAt), UpdatedAt = Timestamp.FromDateTimeOffset(t.UpdatedAt), Waiting = t.Waiting,
    };
}
