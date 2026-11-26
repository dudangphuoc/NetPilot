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

    private static V1.Thread ToProto(ThreadRow t) => new()
    {
        Id = t.Id.ToString(), WorkspaceId = t.WorkspaceId?.ToString() ?? "", Agent = t.Agent, Title = t.Title, Pinned = t.Pinned,
        CreatedAt = Timestamp.FromDateTimeOffset(t.CreatedAt), UpdatedAt = Timestamp.FromDateTimeOffset(t.UpdatedAt),
    };
}
