using Copilot.Cqrs;
using Copilot.Modules.Tasks.Attachments;
using Copilot.Modules.Tasks.Comments;
using Google.Protobuf.WellKnownTypes;
using Grpc.Core;
using V1 = Copilot.Contracts.V1;

namespace Copilot.Channels.Connect;

public sealed class TasksDetailGrpcService(IMediator mediator) : V1.TasksDetailService.TasksDetailServiceBase
{
    public override async Task<V1.ListTaskAttachmentsResponse> ListTaskAttachments(V1.ListTaskAttachmentsRequest r, ServerCallContext context)
    {
        var response = new V1.ListTaskAttachmentsResponse();
        response.Attachments.AddRange((await mediator.Query(new ListTaskAttachmentsQuery(Ws(r.WorkspaceId), Item(r.ItemId)), context.CancellationToken))
            .Select(Attachment));
        return response;
    }

    public override async Task<V1.AddTaskAttachmentResponse> AddTaskAttachment(V1.AddTaskAttachmentRequest r, ServerCallContext context)
    {
        var added = await mediator.Send(new AddTaskAttachmentCommand(Ws(r.WorkspaceId), Item(r.ItemId), ProtoIds.Parse(r.FileId, "file_id"), r.Inline),
            context.CancellationToken);
        return new() { Attachment = Attachment(added) };
    }

    public override async Task<V1.DeleteTaskAttachmentResponse> DeleteTaskAttachment(V1.DeleteTaskAttachmentRequest r, ServerCallContext context)
    {
        await mediator.Send(new DeleteTaskAttachmentCommand(Ws(r.WorkspaceId), ProtoIds.Parse(r.AttachmentId, "attachment_id")), context.CancellationToken);
        return new();
    }

    public override async Task<V1.UpdateTaskCommentResponse> UpdateTaskComment(V1.UpdateTaskCommentRequest r, ServerCallContext context)
    {
        await mediator.Send(new UpdateTaskCommentCommand(Ws(r.WorkspaceId), Comment(r.CommentId), r.Body), context.CancellationToken);
        return new();
    }

    public override async Task<V1.DeleteTaskCommentResponse> DeleteTaskComment(V1.DeleteTaskCommentRequest r, ServerCallContext context)
    {
        await mediator.Send(new DeleteTaskCommentCommand(Ws(r.WorkspaceId), Comment(r.CommentId)), context.CancellationToken);
        return new();
    }

    public override async Task<V1.ListTaskCommentsV2Response> ListTaskCommentsV2(V1.ListTaskCommentsV2Request r, ServerCallContext context)
    {
        var response = new V1.ListTaskCommentsV2Response();
        response.Comments.AddRange((await mediator.Query(new ListTaskCommentsV2Query(Ws(r.WorkspaceId), Item(r.ItemId), r.Limit), context.CancellationToken))
            .Select(CommentView));
        return response;
    }

    private static V1.TaskAttachment Attachment(AttachmentView v) => new()
    {
        Id = v.Row.Id.ToString(), ItemId = v.Row.ItemId.ToString(), FileId = v.Row.FileId.ToString(), Name = v.Row.Name, MediaType = v.Row.MediaType,
        SizeBytes = v.Row.SizeBytes, Inline = v.Row.Inline, CreatedBy = v.Row.CreatedBy?.ToString() ?? "", CreatedAt = Timestamp.FromDateTimeOffset(v.Row.CreatedAt),
        CanDelete = v.CanDelete,
    };

    private static V1.TaskCommentV2 CommentView(TaskCommentView v) => new()
    {
        Id = v.Row.Id.ToString(), ItemId = v.Row.ItemId.ToString(), AuthorPersonId = v.Row.AuthorPersonId?.ToString() ?? "", AuthorName = v.Row.AuthorName ?? "",
        Body = v.Row.Body, Source = v.Row.Source, ExternalId = v.Row.ExternalId ?? "", At = Timestamp.FromDateTimeOffset(v.Row.At), PushError = v.Row.PushError ?? "",
        EditedAt = v.Row.EditedAt is { } e ? Timestamp.FromDateTimeOffset(e) : null, Deleted = v.Row.Deleted, CanEdit = v.CanEdit, CanDelete = v.CanDelete,
    };

    private static Guid Ws(string value) => ProtoIds.Parse(value, "workspace_id");

    private static Guid Item(string value) => ProtoIds.Parse(value, "item_id");

    private static Guid Comment(string value) => ProtoIds.Parse(value, "comment_id");
}
