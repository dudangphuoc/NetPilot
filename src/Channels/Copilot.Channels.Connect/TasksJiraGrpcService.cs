using Copilot.Cqrs;
using Copilot.Modules.Tasks.Jira.Conflicts;
using Copilot.Modules.Tasks.Jira.Connections;
using Copilot.Modules.Tasks.Jira.Persistence;
using Copilot.Modules.Tasks.Jira.Status;
using Google.Protobuf.WellKnownTypes;
using Grpc.Core;
using V1 = Copilot.Contracts.V1;

namespace Copilot.Channels.Connect;

public sealed class TasksJiraGrpcService(IMediator mediator) : V1.TasksJiraService.TasksJiraServiceBase
{
    public override async Task<V1.SaveJiraConnectionResponse> SaveJiraConnection(V1.SaveJiraConnectionRequest r, ServerCallContext context)
    {
        var id = await mediator.Send(new SaveJiraConnectionCommand(Ws(r.WorkspaceId), ProtoIds.ParseOptional(r.Id, "id"), r.Name, r.BaseUrl, r.AuthEmail,
            r.ApiToken is { Length: > 0 } token ? token : null, r.Jql, r.StoryPointField, r.IssueType, r.Cron, r.Timezone, r.Enabled,
            r.WebhookSecret is { Length: > 0 } hook ? hook : null), context.CancellationToken);
        return new V1.SaveJiraConnectionResponse { Id = id.ToString() };
    }

    public override async Task<V1.TestJiraConnectionResponse> TestJiraConnection(V1.TestJiraConnectionRequest r, ServerCallContext context) =>
        new() { AccountName = await mediator.Query(new TestJiraConnectionQuery(Ws(r.WorkspaceId), ProtoIds.Parse(r.Id, "id")), context.CancellationToken) };

    public override async Task<V1.ListJiraConnectionsResponse> ListJiraConnections(V1.ListJiraConnectionsRequest r, ServerCallContext context)
    {
        var rows = await mediator.Query(new ListJiraConnectionsQuery(Ws(r.WorkspaceId)), context.CancellationToken);
        var response = new V1.ListJiraConnectionsResponse();
        response.Connections.AddRange(rows.Select(ToProto));
        return response;
    }

    public override async Task<V1.RunJiraImportResponse> RunJiraImport(V1.RunJiraImportRequest r, ServerCallContext context)
    {
        await mediator.Send(new RunJiraImportCommand(Ws(r.WorkspaceId), ProtoIds.Parse(r.Id, "id")), context.CancellationToken);
        return new V1.RunJiraImportResponse();
    }

    public override async Task<V1.ListJiraSyncRunsResponse> ListJiraSyncRuns(V1.ListJiraSyncRunsRequest r, ServerCallContext context)
    {
        var rows = await mediator.Query(new ListJiraSyncRunsQuery(Ws(r.WorkspaceId), ProtoIds.Parse(r.ConnectionId, "connection_id"), r.Limit),
            context.CancellationToken);
        var response = new V1.ListJiraSyncRunsResponse();
        response.Runs.AddRange(rows.Select(ToProto));
        return response;
    }

    public override async Task<V1.ImportJiraIssuesResponse> ImportJiraIssues(V1.ImportJiraIssuesRequest r, ServerCallContext context)
    {
        var run = await mediator.Send(new ImportJiraIssuesCommand(Ws(r.WorkspaceId), ProtoIds.Parse(r.ConnectionId, "connection_id"), r.Jql),
            context.CancellationToken);
        return new V1.ImportJiraIssuesResponse { Run = ToProto(run) };
    }

    public override async Task<V1.PullJiraStatusResponse> PullJiraStatus(V1.PullJiraStatusRequest r, ServerCallContext context)
    {
        var p = await mediator.Send(new PullJiraStatusCommand(Ws(r.WorkspaceId), ProtoIds.ParseOptional(r.ItemId, "item_id"),
            ProtoIds.ParseOptional(r.ProjectId, "project_id")), context.CancellationToken);
        return new V1.PullJiraStatusResponse
            { Requested = p.Requested, Updated = p.Updated, Unchanged = p.Unchanged, Failed = p.Failed, Missing = p.Missing, Error = p.Error };
    }

    public override async Task<V1.GetTaskJiraLinkResponse> GetTaskJiraLink(V1.GetTaskJiraLinkRequest r, ServerCallContext context)
    {
        var itemId = ProtoIds.Parse(r.ItemId, "item_id");
        var link = await mediator.Query(new GetTaskJiraLinkQuery(Ws(r.WorkspaceId), itemId), context.CancellationToken);
        return new V1.GetTaskJiraLinkResponse { Link = link is null ? null : ToProto(itemId, link) };
    }

    public override async Task<V1.ListJiraTransitionsResponse> ListJiraTransitions(V1.ListJiraTransitionsRequest r, ServerCallContext context)
    {
        var rows = await mediator.Query(new ListJiraTransitionsQuery(Ws(r.WorkspaceId), ProtoIds.Parse(r.ItemId, "item_id")), context.CancellationToken);
        var response = new V1.ListJiraTransitionsResponse();
        response.Transitions.AddRange(rows.Select(t => new V1.JiraTransitionOption { Id = t.Id, Name = t.Name, ToStatus = t.ToStatus, ToCategory = t.ToCategory }));
        return response;
    }

    public override async Task<V1.PushJiraStatusResponse> PushJiraStatus(V1.PushJiraStatusRequest r, ServerCallContext context)
    {
        var itemId = ProtoIds.Parse(r.ItemId, "item_id");
        var link = await mediator.Send(new PushJiraStatusCommand(Ws(r.WorkspaceId), itemId, r.TransitionId), context.CancellationToken);
        return new V1.PushJiraStatusResponse { Link = ToProto(itemId, link) };
    }

    public override async Task<V1.ListJiraConflictsResponse> ListJiraConflicts(V1.ListJiraConflictsRequest r, ServerCallContext context)
    {
        var rows = await mediator.Query(new ListJiraConflictsQuery(Ws(r.WorkspaceId), ProtoIds.ParseOptional(r.ItemId, "item_id")), context.CancellationToken);
        var response = new V1.ListJiraConflictsResponse();
        response.Conflicts.AddRange(rows.Select(c => new V1.JiraConflict
        {
            ItemId = c.ItemId.ToString(), JiraKey = c.JiraKey, Field = c.Field, Base = c.Base ?? "", Local = c.Local ?? "", Remote = c.Remote ?? "",
            At = Timestamp.FromDateTimeOffset(c.At),
        }));
        return response;
    }

    public override async Task<V1.ResolveJiraConflictResponse> ResolveJiraConflict(V1.ResolveJiraConflictRequest r, ServerCallContext context)
    {
        await mediator.Send(new ResolveJiraConflictCommand(Ws(r.WorkspaceId), ProtoIds.Parse(r.ItemId, "item_id"), r.Field, r.Keep), context.CancellationToken);
        return new V1.ResolveJiraConflictResponse();
    }

    private static Guid Ws(string value) => ProtoIds.Parse(value, "workspace_id");

    private static Timestamp? Time(DateTimeOffset? at) => at is { } t ? Timestamp.FromDateTimeOffset(t) : null;

    private static V1.JiraSyncRun ToProto(JiraSyncRunRow s) => new()
    {
        Id = s.Id.ToString(), ConnectionId = s.ConnectionId.ToString(), Trigger = s.Trigger, Status = s.Status, Created = s.Created, Updated = s.Updated,
        Unchanged = s.Unchanged, Failed = s.Failed, Error = s.Error, StartedAt = Timestamp.FromDateTimeOffset(s.StartedAt), FinishedAt = Time(s.FinishedAt),
    };

    private static V1.TaskJiraLink ToProto(Guid itemId, JiraItemLinkRow l) => new()
    {
        ItemId = itemId.ToString(), ConnectionId = l.ConnectionId.ToString(), ConnectionName = l.ConnectionName, JiraKey = l.JiraKey,
        Url = $"{l.BaseUrl.TrimEnd('/')}/browse/{Uri.EscapeDataString(l.JiraKey)}", JiraStatus = l.JiraStatus, JiraStatusCategory = l.JiraStatusCategory,
        JiraStatusAt = Time(l.JiraStatusAt), SyncedAt = Timestamp.FromDateTimeOffset(l.SyncedAt),
    };

    private static V1.JiraConnection ToProto(JiraConnectionView c) => new()
    {
        Id = c.Id.ToString(), Name = c.Name, BaseUrl = c.BaseUrl, AuthEmail = c.AuthEmail, Jql = c.Jql, StoryPointField = c.StoryPointField,
        IssueType = c.IssueType, Cron = c.Cron, Timezone = c.Timezone, Enabled = c.Enabled, Cursor = Time(c.Cursor), NextRunAt = Time(c.NextRunAt),
        RunRequestedAt = Time(c.RunRequestedAt), LastRunId = c.LastRunId?.ToString() ?? "", CreatedAt = Timestamp.FromDateTimeOffset(c.CreatedAt),
        UpdatedAt = Timestamp.FromDateTimeOffset(c.UpdatedAt), HasWebhookSecret = c.HasWebhookSecret,
    };
}
