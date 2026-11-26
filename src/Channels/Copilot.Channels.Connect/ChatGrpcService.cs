using Copilot.Cqrs;
using Copilot.Harness;
using Copilot.Modules.Runs.Commands;
using Copilot.Modules.Runs.Live;
using Copilot.Modules.Runs.Threads;
using Grpc.Core;
using V1 = Copilot.Contracts.V1;

namespace Copilot.Channels.Connect;

/// <summary>ChatService (20/05 §2): a turn starts a background run and streams its events (the run finishes even if
/// the client leaves; Resume picks up with after_seq). Heartbeat after 20 s of silence. Signed-in users only.</summary>
public sealed class ChatGrpcService(IMediator mediator, RunFollower follower) : V1.ChatService.ChatServiceBase
{
    public override async Task Stream(V1.StreamRequest request, IServerStreamWriter<V1.StreamResponse> responseStream, ServerCallContext context)
    {
        var text = request.Messages.LastOrDefault(m => m.Role == "user")?.Text ?? "";
        var tools = request.ClientTools.Select(t => new ClientToolSpec(t.Name, t.Description, t.JsonSchema)).ToList();
        var turn = await mediator.Send(new StartChatCommand(ProtoIds.ParseOptional(request.WorkspaceId, "workspace_id"), request.Agent is { Length: > 0 } agent ? agent : "auto",
            ProtoIds.ParseOptional(request.ThreadId, "thread_id"), ProtoIds.ParseOptional(request.ParentMessageId, "parent_message_id"), text, tools,
            [.. request.FileIds.Select(id => ProtoIds.Parse(id, "file_ids"))], request.Model, request.Environment), context.CancellationToken);
        await responseStream.WriteAsync(new V1.StreamResponse { Turn = ToProto(turn) }, context.CancellationToken);
        await foreach (var e in follower.FollowAsync(turn.RunId, 0, context.CancellationToken))
            await responseStream.WriteAsync(new V1.StreamResponse { Event = ToProto(turn.RunId, e) }, context.CancellationToken);
    }

    public override async Task Regenerate(V1.RegenerateRequest request, IServerStreamWriter<V1.RegenerateResponse> responseStream, ServerCallContext context)
    {
        var turn = await mediator.Send(new RegenerateCommand(ProtoIds.Parse(request.ThreadId, "thread_id"), ProtoIds.Parse(request.UserMessageId, "user_message_id"),
            Model: request.Model),
            context.CancellationToken);
        await responseStream.WriteAsync(new V1.RegenerateResponse { Turn = ToProto(turn) }, context.CancellationToken);
        await foreach (var e in follower.FollowAsync(turn.RunId, 0, context.CancellationToken))
            await responseStream.WriteAsync(new V1.RegenerateResponse { Event = ToProto(turn.RunId, e) }, context.CancellationToken);
    }

    public override async Task Resume(V1.ResumeRequest request, IServerStreamWriter<V1.ResumeResponse> responseStream, ServerCallContext context)
    {
        await mediator.Query(new GetRunQuery(request.RunId, long.MaxValue), context.CancellationToken);
        await foreach (var e in follower.FollowAsync(request.RunId, request.AfterSeq, context.CancellationToken))
            await responseStream.WriteAsync(new V1.ResumeResponse { Event = ToProto(request.RunId, e) }, context.CancellationToken);
    }

    public override async Task<V1.SubmitToolResultResponse> SubmitToolResult(V1.SubmitToolResultRequest request, ServerCallContext context)
    {
        await mediator.Send(new SubmitToolResultCommand(request.RunId, request.CallId, request.ResultJson, request.IsError), context.CancellationToken);
        return new();
    }

    public override async Task<V1.CancelResponse> Cancel(V1.CancelRequest request, ServerCallContext context)
    {
        await mediator.Send(new CancelRunCommand(request.RunId), context.CancellationToken);
        return new();
    }

    private static V1.ChatTurn ToProto(ChatStarted t) => new() { RunId = t.RunId, ThreadId = t.ThreadId.ToString(), UserMessageId = t.UserMessageId.ToString() };

    private static V1.AgentEvent ToProto(string runId, RunEvent? e) =>
        e is null ? new V1.AgentEvent { RunId = runId, Heartbeat = new V1.Heartbeat() } : EventMapper.ToProto(e);
}
