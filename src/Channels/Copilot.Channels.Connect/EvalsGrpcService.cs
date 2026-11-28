using Copilot.Cqrs;
using Copilot.Modules.Evals.Cases;
using Copilot.Modules.Evals.Persistence;
using Copilot.Modules.Evals.Suites;
using Copilot.Modules.Runs.Threads;
using Google.Protobuf.WellKnownTypes;
using Grpc.Core;
using V1 = Copilot.Contracts.V1;

namespace Copilot.Channels.Connect;

/// <summary>EvalsService: maps proto messages to eval and feedback commands/queries (no logic here).</summary>
public sealed class EvalsGrpcService(IMediator mediator) : V1.EvalsService.EvalsServiceBase
{
    public override async Task<V1.ListCasesResponse> ListCases(V1.ListCasesRequest r, ServerCallContext context)
    {
        var rows = await mediator.Query(new ListCasesQuery(ProtoIds.Parse(r.WorkspaceId, "workspace_id")), context.CancellationToken);
        var response = new V1.ListCasesResponse();
        response.Cases.AddRange(rows.Select(ToProto));
        return response;
    }

    public override async Task<V1.SaveCaseResponse> SaveCase(V1.SaveCaseRequest r, ServerCallContext context)
    {
        var criteria = new EvalCriteria([.. r.Criteria?.Contains ?? []], [.. r.Criteria?.NotContains ?? []], [.. r.Criteria?.Tools ?? []],
            r.Criteria?.NoTools ?? false, [.. r.Criteria?.Args ?? []]);
        var id = await mediator.Send(new SaveCaseCommand(ProtoIds.Parse(r.WorkspaceId, "workspace_id"), ProtoIds.ParseOptional(r.Id, "id"), r.Name,
            r.Agent is { Length: > 0 } a ? a : "auto", r.Input, criteria, ProtoIds.ParseOptional(r.SourceMessageId, "source_message_id"),
            r.Suite is { Length: > 0 } s ? s : "default", [.. r.History]), context.CancellationToken);
        return new V1.SaveCaseResponse { Id = id.ToString() };
    }

    public override async Task<V1.DeleteCaseResponse> DeleteCase(V1.DeleteCaseRequest r, ServerCallContext context)
    {
        await mediator.Send(new DeleteCaseCommand(ProtoIds.Parse(r.WorkspaceId, "workspace_id"), ProtoIds.Parse(r.Id, "id")), context.CancellationToken);
        return new V1.DeleteCaseResponse();
    }

    public override async Task<V1.SeedDefaultSuiteResponse> SeedDefaultSuite(V1.SeedDefaultSuiteRequest r, ServerCallContext context) =>
        new() { Added = await mediator.Send(new SeedDefaultSuiteCommand(ProtoIds.Parse(r.WorkspaceId, "workspace_id"), r.Suite is { Length: > 0 } s ? s : "default"), context.CancellationToken) };

    public override async Task<V1.RunSuiteResponse> RunSuite(V1.RunSuiteRequest r, ServerCallContext context) =>
        new() { RunId = (await mediator.Send(new RunSuiteCommand(ProtoIds.Parse(r.WorkspaceId, "workspace_id"), r.Model, r.Suite, r.Repeats > 0 ? r.Repeats : 1), context.CancellationToken)).ToString() };

    public override async Task<V1.ListEvalRunsResponse> ListEvalRuns(V1.ListEvalRunsRequest r, ServerCallContext context)
    {
        var rows = await mediator.Query(new ListEvalRunsQuery(ProtoIds.Parse(r.WorkspaceId, "workspace_id"), r.Limit > 0 ? r.Limit : 20), context.CancellationToken);
        var response = new V1.ListEvalRunsResponse();
        response.Runs.AddRange(rows.Select(ToProto));
        return response;
    }

    public override async Task<V1.ListFeedbackResponse> ListFeedback(V1.ListFeedbackRequest r, ServerCallContext context)
    {
        var rows = await mediator.Query(new ListFeedbackQuery(ProtoIds.Parse(r.WorkspaceId, "workspace_id"), r.Rating), context.CancellationToken);
        var response = new V1.ListFeedbackResponse();
        response.Items.AddRange(rows.Select(f => new V1.Feedback
        {
            MessageId = f.MessageId.ToString(), ThreadId = f.ThreadId.ToString(), Rating = f.Rating, Reason = f.Reason, Question = f.Question, Answer = f.Answer,
            Agent = f.Agent, UserId = f.UserId.ToString(), UpdatedAt = Timestamp.FromDateTimeOffset(f.UpdatedAt),
        }));
        return response;
    }

    private static V1.EvalCase ToProto(CaseRow c)
    {
        var criteria = EvalsJson.ParseCriteria(c.Criteria);
        var proto = new V1.EvalCase
        {
            Id = c.Id.ToString(), Name = c.Name, Agent = c.Agent, Input = c.Input, SourceMessageId = c.SourceMessageId?.ToString() ?? "",
            UpdatedAt = Timestamp.FromDateTimeOffset(c.UpdatedAt), Criteria = new V1.EvalCriteria { NoTools = criteria.NoTools }, Suite = c.Suite,
        };
        proto.History.AddRange(EvalsJson.ParseHistory(c.History));
        proto.Criteria.Args.AddRange(criteria.Args ?? []);
        proto.Criteria.Contains.AddRange(criteria.Contains);
        proto.Criteria.NotContains.AddRange(criteria.NotContains);
        proto.Criteria.Tools.AddRange(criteria.Tools);
        return proto;
    }

    private static V1.EvalRun ToProto(EvalRunRow r)
    {
        var run = new V1.EvalRun
        {
            Id = r.Id.ToString(), Status = r.Status, Total = r.Total, Passed = r.Passed, StartedAt = Timestamp.FromDateTimeOffset(r.StartedAt),
            Model = r.Model, Suite = r.Suite, Repeats = r.Repeats,
        };
        if (r.FinishedAt is { } done) run.FinishedAt = Timestamp.FromDateTimeOffset(done);
        foreach (var c in EvalsJson.ParseResults(r.Results))
        {
            var result = new V1.CaseResult
            {
                CaseId = c.CaseId.ToString(), Name = c.Name, Passed = c.Passed, Answer = c.Answer, DurationMs = c.DurationMs, Repeat = c.Repeat,
                Decision = c.Decision, Steps = c.Steps, ToolErrors = c.ToolErrors,
            };
            result.Arguments.AddRange(c.Arguments ?? []);
            result.Failures.AddRange(c.Failures);
            result.ToolsCalled.AddRange(c.ToolsCalled);
            run.Results.Add(result);
        }
        return run;
    }
}
