using Copilot.Cqrs;
using Copilot.Modules.Tasks.History;
using Copilot.Modules.Tasks.History.Persistence;
using Copilot.Modules.Tasks.History.Releases;
using Copilot.Modules.Tasks.History.Timeline;
using Google.Protobuf.WellKnownTypes;
using Grpc.Core;
using V1 = Copilot.Contracts.V1;

namespace Copilot.Channels.Connect;

public sealed class TasksHistoryGrpcService(IMediator mediator) : V1.TasksHistoryService.TasksHistoryServiceBase
{
    public override async Task<V1.ListTaskTimelineResponse> ListTaskTimeline(V1.ListTaskTimelineRequest r, ServerCallContext context)
    {
        var rows = await mediator.Query(new ListTaskTimelineQuery(Ws(r.WorkspaceId), ProtoIds.ParseOptional(r.ProjectId, "project_id"),
            ProtoIds.ParseOptional(r.ItemId, "item_id"), r.Kind, ProtoIds.ParseOptional(r.BeforeId, "before_id"), r.Limit), context.CancellationToken);
        var response = new V1.ListTaskTimelineResponse();
        response.Entries.AddRange(rows.Select(ToProto));
        return response;
    }

    public override async Task<V1.GetTaskHistoryEntryResponse> GetTaskHistoryEntry(V1.GetTaskHistoryEntryRequest r, ServerCallContext context)
    {
        var view = await mediator.Query(new GetTaskHistoryEntryQuery(Ws(r.WorkspaceId), ProtoIds.Parse(r.Id, "id")), context.CancellationToken);
        var response = new V1.GetTaskHistoryEntryResponse { Entry = ToProto(view.Entry) };
        response.Revisions.AddRange(view.Revisions.Select(v => new V1.TaskHistoryRevision
        {
            Revision = v.Revision, Body = v.Body, EditedBy = v.EditedBy?.ToString() ?? "", EditedAt = Timestamp.FromDateTimeOffset(v.EditedAt),
        }));
        return response;
    }

    public override async Task<V1.AddTaskHistoryEntryResponse> AddTaskHistoryEntry(V1.AddTaskHistoryEntryRequest r, ServerCallContext context) =>
        new()
        {
            Entry = ToProto(await mediator.Send(new AddTaskHistoryEntryCommand(Ws(r.WorkspaceId), r.Kind, r.Body, ProtoIds.ParseOptional(r.ProjectId, "project_id"),
                ProtoIds.ParseOptional(r.ItemId, "item_id")), context.CancellationToken)),
        };

    public override async Task<V1.EditTaskHistoryEntryResponse> EditTaskHistoryEntry(V1.EditTaskHistoryEntryRequest r, ServerCallContext context) =>
        new()
        {
            Entry = ToProto(await mediator.Send(new EditTaskHistoryEntryCommand(Ws(r.WorkspaceId), ProtoIds.Parse(r.Id, "id"), r.Body,
                r.ExpectedRevision > 0 ? r.ExpectedRevision : null), context.CancellationToken)),
        };

    public override async Task<V1.SearchTaskHistoryResponse> SearchTaskHistory(V1.SearchTaskHistoryRequest r, ServerCallContext context)
    {
        var rows = await mediator.Query(new SearchTaskHistoryQuery(Ws(r.WorkspaceId), r.Query, ProtoIds.ParseOptional(r.ProjectId, "project_id"), r.Limit),
            context.CancellationToken);
        var response = new V1.SearchTaskHistoryResponse();
        response.Entries.AddRange(rows.Select(ToProto));
        return response;
    }

    public override async Task<V1.CollectTaskReleaseResponse> CollectTaskRelease(V1.CollectTaskReleaseRequest r, ServerCallContext context)
    {
        var c = await mediator.Query(new CollectTaskReleaseQuery(Ws(r.WorkspaceId), ProtoIds.ParseOptional(r.ProjectId, "project_id"),
            r.From?.ToDateTimeOffset(), r.To?.ToDateTimeOffset()), context.CancellationToken);
        var response = new V1.CollectTaskReleaseResponse
        {
            From = Stamp(c.From), To = Timestamp.FromDateTimeOffset(c.To), PreviousVersion = c.PreviousVersion ?? "", SuggestedVersion = c.SuggestedVersion,
        };
        response.PullRequests.AddRange(c.PullRequests.Select(p => ToProto(p)));
        response.Tasks.AddRange(c.Tasks.Select(ToProto));
        response.Decisions.AddRange(c.Decisions.Select(ToProto));
        return response;
    }

    public override async Task<V1.SaveTaskReleaseDraftResponse> SaveTaskReleaseDraft(V1.SaveTaskReleaseDraftRequest r, ServerCallContext context) =>
        new()
        {
            Release = ToProto(await mediator.Send(new SaveTaskReleaseDraftCommand(Ws(r.WorkspaceId), ProtoIds.ParseOptional(r.ProjectId, "project_id"), r.Version,
                r.Title, r.Body, r.ManualNotes, r.From?.ToDateTimeOffset(), r.To?.ToDateTimeOffset()), context.CancellationToken)),
        };

    public override async Task<V1.DraftTaskReleaseResponse> DraftTaskRelease(V1.DraftTaskReleaseRequest r, ServerCallContext context) =>
        new()
        {
            Release = ToProto(await mediator.Send(new DraftTaskReleaseCommand(Ws(r.WorkspaceId), ProtoIds.ParseOptional(r.ProjectId, "project_id"), r.Version,
                r.ManualNotes, r.Instructions, r.From?.ToDateTimeOffset(), r.To?.ToDateTimeOffset(), r.Kind), context.CancellationToken)),
        };

    public override async Task<V1.PublishTaskReleaseResponse> PublishTaskRelease(V1.PublishTaskReleaseRequest r, ServerCallContext context) =>
        new() { Release = ToProto(await mediator.Send(new PublishTaskReleaseCommand(Ws(r.WorkspaceId), ProtoIds.Parse(r.Id, "id")), context.CancellationToken)) };

    public override async Task<V1.ListTaskReleasesResponse> ListTaskReleases(V1.ListTaskReleasesRequest r, ServerCallContext context)
    {
        var rows = await mediator.Query(new ListTaskReleasesQuery(Ws(r.WorkspaceId), ProtoIds.ParseOptional(r.ProjectId, "project_id"), r.Version, r.Limit),
            context.CancellationToken);
        var response = new V1.ListTaskReleasesResponse();
        response.Releases.AddRange(rows.Select(ToProto));
        return response;
    }

    public override async Task<V1.GetTaskReleaseResponse> GetTaskRelease(V1.GetTaskReleaseRequest r, ServerCallContext context) =>
        new() { Release = ToProto(await mediator.Query(new GetTaskReleaseQuery(Ws(r.WorkspaceId), ProtoIds.Parse(r.Id, "id")), context.CancellationToken)) };

    public override async Task<V1.ListTaskItemReleasesResponse> ListTaskItemReleases(V1.ListTaskItemReleasesRequest r, ServerCallContext context)
    {
        var rows = await mediator.Query(new ListTaskItemReleasesQuery(Ws(r.WorkspaceId), ProtoIds.Parse(r.ItemId, "item_id")), context.CancellationToken);
        var response = new V1.ListTaskItemReleasesResponse();
        response.Releases.AddRange(rows.Select(x => new V1.TaskItemRelease
        {
            Id = x.Id.ToString(), ProjectId = x.ProjectId?.ToString() ?? "", Version = x.Version, Revision = x.Revision, Status = x.Status, Title = x.Title,
            PublishedAt = Stamp(x.PublishedAt), UpdatedAt = Timestamp.FromDateTimeOffset(x.UpdatedAt),
        }));
        return response;
    }

    public override async Task<V1.ListTaskReleaseDocumentsResponse> ListTaskReleaseDocuments(V1.ListTaskReleaseDocumentsRequest r, ServerCallContext context)
    {
        var rows = await mediator.Query(new ListTaskReleaseDocumentsQuery(Ws(r.WorkspaceId), ProtoIds.Parse(r.ReleaseId, "release_id")), context.CancellationToken);
        var response = new V1.ListTaskReleaseDocumentsResponse();
        response.Documents.AddRange(rows.Select(ToProto));
        return response;
    }

    public override async Task<V1.SaveTaskReleaseDocumentResponse> SaveTaskReleaseDocument(V1.SaveTaskReleaseDocumentRequest r, ServerCallContext context) =>
        new()
        {
            Document = ToProto(await mediator.Send(new SaveTaskReleaseDocumentCommand(Ws(r.WorkspaceId), ProtoIds.Parse(r.ReleaseId, "release_id"), r.Kind, r.Body),
                context.CancellationToken)),
        };

    private static V1.TaskReleaseDocument ToProto(ReleaseDocumentRow d) => new()
    {
        Id = d.Id.ToString(), ReleaseId = d.ReleaseId.ToString(), Kind = d.Kind, Body = d.Body, DraftSource = d.DraftSource,
        UpdatedBy = d.UpdatedBy?.ToString() ?? "", UpdatedAt = Timestamp.FromDateTimeOffset(d.UpdatedAt),
    };

    private static Guid Ws(string value) => ProtoIds.Parse(value, "workspace_id");

    private static Timestamp? Stamp(DateTimeOffset? value) => value is { } v ? Timestamp.FromDateTimeOffset(v) : null;

    private static V1.TaskHistoryEntry ToProto(EntryRow e) => new()
    {
        Id = e.Id.ToString(), ProjectId = e.ProjectId?.ToString() ?? "", ItemId = e.ItemId?.ToString() ?? "", Kind = e.Kind, RefJson = e.Ref, Body = e.Body,
        AuthorPersonId = e.AuthorPersonId?.ToString() ?? "", AuthorUserId = e.AuthorUserId?.ToString() ?? "", At = Timestamp.FromDateTimeOffset(e.At),
        Editable = e.Editable, Revision = e.Revision, UpdatedAt = Timestamp.FromDateTimeOffset(e.UpdatedAt),
    };

    private static V1.TaskReleasePullRequest ToProto(Copilot.Modules.Tasks.Extensibility.TaskPullRequest p) => new()
    {
        Repo = p.Repo, Number = p.Number, Title = p.Title, Url = p.Url, AuthorLogin = p.AuthorLogin, MergedAt = Stamp(p.MergedAt),
    };

    private static V1.TaskReleaseTask ToProto(ReleaseTaskRow t) => new()
    {
        ItemId = t.ItemId.ToString(), Key = t.Key, Summary = t.Body, At = Timestamp.FromDateTimeOffset(t.At),
    };

    private static V1.TaskRelease ToProto(ReleaseRow r)
    {
        var release = new V1.TaskRelease
        {
            Id = r.Id.ToString(), ProjectId = r.ProjectId?.ToString() ?? "", Version = r.Version, Revision = r.Revision, Status = r.Status, Title = r.Title,
            Body = r.Body, ManualNotes = r.ManualNotes, RangeFrom = Stamp(r.RangeFrom), RangeTo = Timestamp.FromDateTimeOffset(r.RangeTo),
            CreatedBy = r.CreatedBy?.ToString() ?? "", CreatedAt = Timestamp.FromDateTimeOffset(r.CreatedAt), UpdatedAt = Timestamp.FromDateTimeOffset(r.UpdatedAt),
            PublishedBy = r.PublishedBy?.ToString() ?? "", PublishedAt = Stamp(r.PublishedAt),
        };
        release.PullRequests.AddRange(HistoryJson.PullRequests(r.PrRefs).Select(p => ToProto(p)));
        release.Tasks.AddRange(HistoryJson.Tasks(r.ItemRefs).Select(ToProto));
        return release;
    }
}
