using Copilot.Cqrs;
using Copilot.Modules.Tasks.Jira.Conflicts;
using Copilot.Modules.Tasks.Jira.Connections;
using Copilot.Modules.Tasks.Jira.Persistence;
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
        response.Runs.AddRange(rows.Select(s => new V1.JiraSyncRun
        {
            Id = s.Id.ToString(), ConnectionId = s.ConnectionId.ToString(), Trigger = s.Trigger, Status = s.Status, Created = s.Created, Updated = s.Updated,
            Unchanged = s.Unchanged, Failed = s.Failed, Error = s.Error, StartedAt = Timestamp.FromDateTimeOffset(s.StartedAt), FinishedAt = Time(s.FinishedAt),
        }));
        return response;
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

    private static V1.JiraConnection ToProto(JiraConnectionView c) => new()
    {
        Id = c.Id.ToString(), Name = c.Name, BaseUrl = c.BaseUrl, AuthEmail = c.AuthEmail, Jql = c.Jql, StoryPointField = c.StoryPointField,
        IssueType = c.IssueType, Cron = c.Cron, Timezone = c.Timezone, Enabled = c.Enabled, Cursor = Time(c.Cursor), NextRunAt = Time(c.NextRunAt),
        RunRequestedAt = Time(c.RunRequestedAt), LastRunId = c.LastRunId?.ToString() ?? "", CreatedAt = Timestamp.FromDateTimeOffset(c.CreatedAt),
        UpdatedAt = Timestamp.FromDateTimeOffset(c.UpdatedAt), HasWebhookSecret = c.HasWebhookSecret,
    };
}
