using Copilot.Cqrs;
using Copilot.Modules.Tasks.Jira.Conflicts;
using Copilot.Modules.Tasks.Jira.Connections;
using Copilot.Modules.Tasks.Jira.Global;
using Copilot.Modules.Tasks.Jira.Persistence;
using Copilot.Modules.Tasks.Jira.Status;
using Google.Protobuf.WellKnownTypes;
using Grpc.Core;
using V1 = Copilot.Contracts.V1;

namespace Copilot.Channels.Connect;

public sealed class TasksJiraGrpcService(IMediator mediator) : V1.TasksJiraService.TasksJiraServiceBase
{
    public override async Task<V1.ListGlobalJiraConnectionsResponse> ListGlobalJiraConnections(V1.ListGlobalJiraConnectionsRequest r, ServerCallContext context)
    {
        var rows = await mediator.Query(new ListGlobalJiraConnectionsQuery(), context.CancellationToken);
        var response = new V1.ListGlobalJiraConnectionsResponse();
        response.Connections.AddRange(rows.Select(g => new V1.GlobalJiraConnection
        {
            Id = g.Id.ToString(), Name = g.Name, BaseUrl = g.BaseUrl, AuthEmail = g.AuthEmail, WebhookPath = $"/hooks/jira/global/{g.Id}", Projects = g.Projects,
            CreatedAt = Timestamp.FromDateTimeOffset(g.CreatedAt), UpdatedAt = Timestamp.FromDateTimeOffset(g.UpdatedAt), HasWebhook = g.Webhook,
            PollMinutes = g.PollMinutes, LastSyncAt = g.LastSyncAt is { } last ? Timestamp.FromDateTimeOffset(last) : null,
            NextRunAt = g.NextRunAt is { } next ? Timestamp.FromDateTimeOffset(next) : null, LastError = g.LastError,
        }));
        return response;
    }

    public override async Task<V1.SaveGlobalJiraConnectionResponse> SaveGlobalJiraConnection(V1.SaveGlobalJiraConnectionRequest r, ServerCallContext context)
    {
        var id = await mediator.Send(new SaveGlobalJiraConnectionCommand(ProtoIds.ParseOptional(r.Id, "id"), r.Name, r.BaseUrl, r.AuthEmail,
            r.ApiToken is { Length: > 0 } token ? token : null, r.WebhookSecret is { Length: > 0 } hook ? hook : null, r.PollMinutes), context.CancellationToken);
        return new V1.SaveGlobalJiraConnectionResponse { Id = id.ToString() };
    }

    public override async Task<V1.DeleteGlobalJiraConnectionResponse> DeleteGlobalJiraConnection(V1.DeleteGlobalJiraConnectionRequest r, ServerCallContext context)
    {
        await mediator.Send(new DeleteGlobalJiraConnectionCommand(ProtoIds.Parse(r.Id, "id")), context.CancellationToken);
        return new V1.DeleteGlobalJiraConnectionResponse();
    }

    public override async Task<V1.RunGlobalJiraSyncResponse> RunGlobalJiraSync(V1.RunGlobalJiraSyncRequest r, ServerCallContext context) =>
        new() { Requested = await mediator.Send(new RunGlobalJiraSyncCommand(ProtoIds.Parse(r.Id, "id")), context.CancellationToken) };

    public override async Task<V1.ListGlobalJiraProjectsResponse> ListGlobalJiraProjects(V1.ListGlobalJiraProjectsRequest r, ServerCallContext context)
    {
        var rows = await mediator.Query(new ListGlobalJiraProjectsQuery(ProtoIds.Parse(r.Id, "id"), ProtoIds.ParseOptional(r.ProjectId, "project_id")), context.CancellationToken);
        var response = new V1.ListGlobalJiraProjectsResponse();
        response.Projects.AddRange(rows.Select(p => new V1.JiraProjectOption { Key = p.Key, Name = p.Name }));
        return response;
    }

    public override async Task<V1.CountGlobalJiraIssuesResponse> CountGlobalJiraIssues(V1.CountGlobalJiraIssuesRequest r, ServerCallContext context) =>
        new()
        {
            Count = await mediator.Query(new CountGlobalJiraIssuesQuery(ProtoIds.Parse(r.Id, "id"), ProtoIds.ParseOptional(r.ProjectId, "project_id"),
                r.JiraProjectKey, r.Jql), context.CancellationToken),
        };

    public override async Task<V1.PullJiraIssuesResponse> PullJiraIssues(V1.PullJiraIssuesRequest r, ServerCallContext context)
    {
        var p = await mediator.Send(new PullJiraIssuesCommand(ProtoIds.ParseOptional(r.GlobalConnectionId, "global_connection_id"),
            ProtoIds.ParseOptional(r.ProjectId, "project_id"), r.Keys), context.CancellationToken);
        var response = new V1.PullJiraIssuesResponse
        {
            Requested = p.Requested, Created = p.Created, Updated = p.Updated, Unchanged = p.Unchanged, Failed = p.Failed, Missing = p.Missing, Error = p.Error,
        };
        response.Items.AddRange(p.Items.Select(i => new V1.PullJiraIssueOutcome { Key = i.Key, Outcome = i.Outcome, Reason = i.Reason }));
        return response;
    }

    public override async Task<V1.CleanupProjectJiraResponse> CleanupProjectJira(V1.CleanupProjectJiraRequest r, ServerCallContext context)
    {
        var result = await mediator.Send(new CleanupProjectJiraCommand(ProtoIds.Parse(r.ProjectId, "project_id"), r.KeepKeys, r.DryRun), context.CancellationToken);
        var response = new V1.CleanupProjectJiraResponse { Count = result.Count };
        response.SampleKeys.AddRange(result.SampleKeys);
        return response;
    }

    public override async Task<V1.ImportProjectJiraResponse> ImportProjectJira(V1.ImportProjectJiraRequest r, ServerCallContext context) =>
        new() { Run = ToProto(await mediator.Send(new ImportProjectJiraCommand(ProtoIds.Parse(r.ProjectId, "project_id"), r.Jql), context.CancellationToken)) };

    public override async Task<V1.TestGlobalJiraConnectionResponse> TestGlobalJiraConnection(V1.TestGlobalJiraConnectionRequest r, ServerCallContext context) =>
        new() { AccountName = await mediator.Query(new TestGlobalJiraConnectionQuery(ProtoIds.Parse(r.Id, "id")), context.CancellationToken) };

    public override async Task<V1.GetProjectJiraResponse> GetProjectJira(V1.GetProjectJiraRequest r, ServerCallContext context)
    {
        var j = await mediator.Query(new GetProjectJiraQuery(ProtoIds.Parse(r.ProjectId, "project_id")), context.CancellationToken);
        return new V1.GetProjectJiraResponse
        {
            Jira = new V1.ProjectJira
            {
                ConnectionId = j.ConnectionId?.ToString() ?? "", GlobalConnectionId = j.GlobalConnectionId?.ToString() ?? "", GlobalName = j.GlobalName,
                BaseUrl = j.BaseUrl, JiraProjectKey = j.JiraProjectKey, Jql = j.Jql, StoryPointField = j.StoryPointField, IssueType = j.IssueType, Cron = j.Cron,
                Timezone = j.Timezone, Enabled = j.Enabled, SyncScope = j.SyncScope,
            },
        };
    }

    public override async Task<V1.SetProjectJiraResponse> SetProjectJira(V1.SetProjectJiraRequest r, ServerCallContext context)
    {
        var id = await mediator.Send(new SetProjectJiraCommand(ProtoIds.Parse(r.ProjectId, "project_id"), ProtoIds.Parse(r.GlobalConnectionId, "global_connection_id"),
            r.JiraProjectKey, r.Jql, r.StoryPointField, r.IssueType, r.Cron, r.Timezone, r.Enabled, r.SyncScope), context.CancellationToken);
        return new V1.SetProjectJiraResponse { ConnectionId = id.ToString() };
    }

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
        Id = c.Id.ToString(), Name = c.Name, BaseUrl = c.BaseUrl, Jql = c.Jql, StoryPointField = c.StoryPointField,
        IssueType = c.IssueType, Cron = c.Cron, Timezone = c.Timezone, Enabled = c.Enabled, Cursor = Time(c.Cursor), NextRunAt = Time(c.NextRunAt),
        RunRequestedAt = Time(c.RunRequestedAt), LastRunId = c.LastRunId?.ToString() ?? "", CreatedAt = Timestamp.FromDateTimeOffset(c.CreatedAt),
        UpdatedAt = Timestamp.FromDateTimeOffset(c.UpdatedAt), GlobalConnectionId = c.GlobalConnectionId.ToString(), GlobalName = c.GlobalName,
    };
}
