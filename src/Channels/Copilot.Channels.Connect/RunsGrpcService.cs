using Copilot.Cqrs;
using Copilot.Harness;
using Copilot.Modules.Runs.Commands;
using Copilot.Modules.Runs.Persistence;
using Copilot.Data;
using Google.Protobuf.WellKnownTypes;
using Grpc.Core;
using V1 = Copilot.Contracts.V1;

namespace Copilot.Channels.Connect;

/// <summary>RunService: stored runs, approvals, cancel/resume; WatchRun polls the event log (works across
/// processes).</summary>
public sealed class RunsGrpcService(IMediator mediator, Copilot.Modules.Runs.Live.RunEventHub hub) : V1.RunService.RunServiceBase
{
    public static readonly TimeSpan WatchPoll = TimeSpan.FromMilliseconds(300);

    public override async Task<V1.ListRunsResponse> ListRuns(V1.ListRunsRequest r, ServerCallContext context)
    {
        RunStatus? status = r.Status.Length == 0 ? null
            : System.Enum.TryParse<RunStatus>(r.Status, true, out var s) ? s : throw new InvalidArgumentException("VALIDATION_FAILED", "Unknown status");
        var rows = await mediator.Query(new ListRunsQuery(ProtoIds.ParseOptional(r.WorkspaceId, "workspace_id"), status, r.Limit > 0 ? r.Limit : 50), context.CancellationToken);
        var response = new V1.ListRunsResponse();
        response.Runs.AddRange(rows.Select(ToProto));
        return response;
    }

    public override async Task<V1.GetRunResponse> GetRun(V1.GetRunRequest r, ServerCallContext context)
    {
        var detail = await mediator.Query(new GetRunQuery(r.RunId, r.AfterSeq), context.CancellationToken);
        var response = new V1.GetRunResponse { Run = ToProto(detail.Run) };
        response.Events.AddRange(detail.Events.Select(ToProto));
        response.Approvals.AddRange(detail.Approvals.Select(ToProto));
        return response;
    }

    public override async Task<V1.GetSessionResponse> GetSession(V1.GetSessionRequest r, ServerCallContext context)
    {
        var detail = await mediator.Query(new GetSessionQuery(r.RunId), context.CancellationToken);
        var response = new V1.GetSessionResponse { ThreadId = detail.ThreadId?.ToString() ?? "" };
        response.Runs.AddRange(detail.Runs.Select(ToProto));
        response.Messages.AddRange(detail.Messages.Select(m => new V1.SessionMessage
        {
            Id = m.Id.ToString(), ParentId = m.ParentId?.ToString() ?? "", Role = m.Role, Text = m.Text, RunId = m.RunId ?? "",
            CreatedAt = Timestamp.FromDateTimeOffset(m.CreatedAt),
        }));
        return response;
    }

    public override async Task WatchRuns(V1.WatchRunsRequest r, IServerStreamWriter<V1.WatchRunsResponse> stream, ServerCallContext context)
    {
        RunStatus? status = r.Status.Length == 0 ? null
            : System.Enum.TryParse<RunStatus>(r.Status, true, out var s) ? s : throw new InvalidArgumentException("VALIDATION_FAILED", "Unknown status");
        var seen = new Dictionary<string, DateTimeOffset>();
        while (!context.CancellationToken.IsCancellationRequested)
        {
            var rows = await mediator.Query(new ListRunsQuery(ProtoIds.ParseOptional(r.WorkspaceId, "workspace_id"), status, r.Limit > 0 ? r.Limit : 50),
                context.CancellationToken);
            foreach (var row in rows.Where(x => !seen.TryGetValue(x.Id, out var at) || at != x.UpdatedAt).Reverse())
            {
                await stream.WriteAsync(new V1.WatchRunsResponse { Run = ToProto(row) }, context.CancellationToken);
                seen[row.Id] = row.UpdatedAt;
            }
            await Task.WhenAny(hub.NextChangeAsync(), Task.Delay(TimeSpan.FromSeconds(10), context.CancellationToken));
            await Task.Delay(TimeSpan.FromMilliseconds(500), context.CancellationToken);
        }
    }

    public override async Task<V1.ReplayRunResponse> ReplayRun(V1.ReplayRunRequest r, ServerCallContext context) =>
        new() { RunId = await mediator.Send(new ReplayRunCommand(ProtoIds.Parse(r.WorkspaceId, "workspace_id"), r.RunId, r.FromStep), context.CancellationToken) };

    public override async Task<V1.GetUsageResponse> GetUsage(V1.GetUsageRequest r, ServerCallContext context)
    {
        var view = await mediator.Query(new GetUsageQuery(ProtoIds.Parse(r.WorkspaceId, "workspace_id"), r.Days > 0 ? r.Days : 30, r.Mine), context.CancellationToken);
        var response = new V1.GetUsageResponse { WorkspaceWide = view.WorkspaceWide };
        response.Rows.AddRange(view.Rows.Select(u => new V1.UsageRow
        {
            Day = Timestamp.FromDateTimeOffset(u.Day), Agent = u.Agent, UserId = u.UserId?.ToString() ?? "", Runs = u.Runs, Failed = u.Failed,
            InputTokens = u.InputTokens, OutputTokens = u.OutputTokens, CostMicros = u.CostMicros,
        }));
        return response;
    }

    public override async Task WatchRun(V1.WatchRunRequest r, IServerStreamWriter<V1.WatchRunResponse> stream, ServerCallContext context)
    {
        var after = r.AfterSeq;
        while (!context.CancellationToken.IsCancellationRequested)
        {
            var detail = await mediator.Query(new GetRunQuery(r.RunId, after), context.CancellationToken);
            foreach (var e in detail.Events)
            {
                await stream.WriteAsync(new V1.WatchRunResponse { Event = ToProto(e) }, context.CancellationToken);
                after = e.Seq;
            }
            if (detail.Events.Count == 0 && detail.Run.Status is RunStatus.Completed or RunStatus.Failed or RunStatus.Cancelled)
            {
                await stream.WriteAsync(new V1.WatchRunResponse { Run = ToProto(detail.Run) }, context.CancellationToken);
                return;
            }
            if (detail.Events.Count == 0) await Task.Delay(WatchPoll, context.CancellationToken);
        }
    }

    public override async Task<V1.DecideApprovalResponse> DecideApproval(V1.DecideApprovalRequest r, ServerCallContext context)
    {
        await mediator.Send(new DecideApprovalCommand(r.ApprovalId, r.Approve, r.ArgsJsonOverride.Length > 0 ? r.ArgsJsonOverride : null), context.CancellationToken);
        return new();
    }

    public override async Task<V1.CancelRunResponse> CancelRun(V1.CancelRunRequest r, ServerCallContext context)
    {
        await mediator.Send(new CancelRunCommand(r.RunId), context.CancellationToken);
        return new();
    }

    public override async Task<V1.ResumeRunResponse> ResumeRun(V1.ResumeRunRequest r, ServerCallContext context)
    {
        await mediator.Send(new ResumeRunCommand(r.RunId), context.CancellationToken);
        return new();
    }

    public override async Task<V1.ListApprovalsResponse> ListApprovals(V1.ListApprovalsRequest r, ServerCallContext context)
    {
        if (r.WorkspaceId.Length == 0)
        {
            var mine = new V1.ListApprovalsResponse();
            mine.Approvals.AddRange((await mediator.Query(new ListMyMcpApprovalsQuery(), context.CancellationToken)).Select(a => new V1.Approval
            {
                Id = a.Id, RunId = a.RunId, CallId = a.CallId, Tool = a.Tool, ArgsJson = a.Args, Rule = a.Rule, Status = SqlMapping.EnumToDb(a.Status),
                Agent = a.Agent, CreatedAt = Timestamp.FromDateTimeOffset(a.CreatedAt),
            }));
            return mine;
        }
        ApprovalStatus? status = r.Status switch
        {
            "" or "pending" => ApprovalStatus.Pending,
            "approved" => ApprovalStatus.Approved,
            "rejected" => ApprovalStatus.Rejected,
            "all" => null,
            _ => throw new InvalidArgumentException("VALIDATION_FAILED", "status: pending | approved | rejected | all"),
        };
        var rows = await mediator.Query(new ListApprovalsQuery(ProtoIds.Parse(r.WorkspaceId, "workspace_id"), status, r.Limit > 0 ? r.Limit : 100), context.CancellationToken);
        var response = new V1.ListApprovalsResponse();
        response.Approvals.AddRange(rows.Select(ToProto));
        return response;
    }

    private static V1.Approval ToProto(ApprovalRow a) => new()
    {
        Id = a.Id, RunId = a.RunId, CallId = a.CallId, Tool = a.Tool, ArgsJson = a.Args, Rule = a.Rule, Status = SqlMapping.EnumToDb(a.Status), DecidedBy = a.DecidedBy?.ToString() ?? "",
    };

    private static V1.RunSummary ToProto(RunRow r) => new()
    {
        Id = r.Id, WorkspaceId = r.WorkspaceId?.ToString() ?? "", UserId = r.UserId?.ToString() ?? "", ThreadId = r.ThreadId, Agent = r.Agent, AgentVersion = r.AgentVersion,
        Status = SqlMapping.EnumToDb(r.Status), InputTokens = r.InputTokens, OutputTokens = r.OutputTokens,
        CreatedAt = Timestamp.FromDateTimeOffset(r.CreatedAt), UpdatedAt = Timestamp.FromDateTimeOffset(r.UpdatedAt),
        Environment = r.Environment, Title = r.Title, Question = r.Question, Model = r.Model, Error = r.Error, CostMicros = r.CostMicros,
    };

    private static V1.RunEventRecord ToProto(RunEventRow e) => new() { Seq = e.Seq, At = Timestamp.FromDateTimeOffset(e.At), Type = e.Type, PayloadJson = e.Payload };
}
