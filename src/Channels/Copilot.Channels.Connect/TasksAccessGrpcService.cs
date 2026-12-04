using Copilot.Cqrs;
using Copilot.Modules.Tasks.Access;
using Google.Protobuf.WellKnownTypes;
using Grpc.Core;
using V1 = Copilot.Contracts.V1;

namespace Copilot.Channels.Connect;

public sealed partial class TasksAccessGrpcService(IMediator mediator) : V1.TasksAccessService.TasksAccessServiceBase
{
    public override async Task<V1.InviteProjectMemberResponse> InviteProjectMember(V1.InviteProjectMemberRequest r, ServerCallContext context)
    {
        var created = await mediator.Send(new InviteProjectMemberCommand(Project(r.ProjectId), r.Name, r.Email, r.Role), context.CancellationToken);
        return new() { InviteId = created.InviteId.ToString(), Link = created.Link, Mailed = created.Mailed };
    }

    public override async Task<V1.ListProjectInvitesResponse> ListProjectInvites(V1.ListProjectInvitesRequest r, ServerCallContext context)
    {
        var response = new V1.ListProjectInvitesResponse();
        response.Invites.AddRange((await mediator.Query(new ListProjectInvitesQuery(Project(r.ProjectId)), context.CancellationToken)).Select(Invite));
        return response;
    }

    public override async Task<V1.RevokeProjectInviteResponse> RevokeProjectInvite(V1.RevokeProjectInviteRequest r, ServerCallContext context)
    {
        await mediator.Send(new RevokeProjectInviteCommand(Project(r.ProjectId), ProtoIds.Parse(r.InviteId, "invite_id")), context.CancellationToken);
        return new();
    }

    public override async Task<V1.AcceptProjectInviteResponse> AcceptProjectInvite(V1.AcceptProjectInviteRequest r, ServerCallContext context)
    {
        var accepted = await mediator.Send(new AcceptProjectInviteCommand(r.Token), context.CancellationToken);
        return new() { ProjectId = accepted.ProjectId.ToString(), WorkspaceId = accepted.WorkspaceId.ToString(), Role = accepted.Role };
    }

    public override async Task<V1.ListMyInvitesResponse> ListMyInvites(V1.ListMyInvitesRequest r, ServerCallContext context)
    {
        var response = new V1.ListMyInvitesResponse();
        response.Invites.AddRange((await mediator.Query(new ListMyInvitesQuery(), context.CancellationToken)).Select(Invite));
        return response;
    }

    public override async Task<V1.RotateProjectJoinCodeResponse> RotateProjectJoinCode(V1.RotateProjectJoinCodeRequest r, ServerCallContext context) =>
        new() { JoinCode = await mediator.Send(new RotateProjectJoinCodeCommand(Project(r.ProjectId), r.Enabled), context.CancellationToken) };

    public override async Task<V1.GetJoinTargetResponse> GetJoinTarget(V1.GetJoinTargetRequest r, ServerCallContext context)
    {
        var target = await mediator.Query(new GetJoinTargetQuery(r.JoinCode), context.CancellationToken);
        return new() { ProjectName = target.ProjectName, ProjectKey = target.ProjectKey };
    }

    public override async Task<V1.RequestProjectJoinResponse> RequestProjectJoin(V1.RequestProjectJoinRequest r, ServerCallContext context) =>
        new() { RequestId = (await mediator.Send(new RequestProjectJoinCommand(r.JoinCode, r.Role, r.Message), context.CancellationToken)).ToString() };

    public override async Task<V1.ListProjectJoinRequestsResponse> ListProjectJoinRequests(V1.ListProjectJoinRequestsRequest r, ServerCallContext context)
    {
        var response = new V1.ListProjectJoinRequestsResponse();
        response.Requests.AddRange((await mediator.Query(new ListProjectJoinRequestsQuery(Project(r.ProjectId)), context.CancellationToken)).Select(Request));
        return response;
    }

    public override async Task<V1.DecideProjectJoinRequestResponse> DecideProjectJoinRequest(V1.DecideProjectJoinRequestRequest r, ServerCallContext context)
    {
        var decided = await mediator.Send(new DecideProjectJoinRequestCommand(ProtoIds.Parse(r.RequestId, "request_id"), r.Approve, r.Role),
            context.CancellationToken);
        return new() { Request = Request(decided) };
    }

    public override async Task<V1.ListMyJoinRequestsResponse> ListMyJoinRequests(V1.ListMyJoinRequestsRequest r, ServerCallContext context)
    {
        var response = new V1.ListMyJoinRequestsResponse();
        response.Requests.AddRange((await mediator.Query(new ListMyJoinRequestsQuery(), context.CancellationToken)).Select(Request));
        return response;
    }

    public override async Task<V1.CancelMyJoinRequestResponse> CancelMyJoinRequest(V1.CancelMyJoinRequestRequest r, ServerCallContext context)
    {
        await mediator.Send(new CancelMyJoinRequestCommand(ProtoIds.Parse(r.RequestId, "request_id")), context.CancellationToken);
        return new();
    }

    public override async Task<V1.ListProjectAccessAuditResponse> ListProjectAccessAudit(V1.ListProjectAccessAuditRequest r, ServerCallContext context)
    {
        var response = new V1.ListProjectAccessAuditResponse();
        response.Entries.AddRange((await mediator.Query(new ListProjectAccessAuditQuery(Project(r.ProjectId), r.Limit), context.CancellationToken)).Select(Audit));
        return response;
    }

    public static V1.ProjectInvite Invite(ProjectInviteRow i) => new()
    {
        Id = i.Id.ToString(), ProjectId = i.ProjectId.ToString(), ProjectName = i.ProjectName, ProjectKey = i.ProjectKey, Name = i.Name, Email = i.Email,
        Role = i.Role, CreatedBy = i.CreatedBy.ToString(), CreatedAt = Timestamp.FromDateTimeOffset(i.CreatedAt), ExpiresAt = Timestamp.FromDateTimeOffset(i.ExpiresAt),
        AcceptedAt = Ts(i.AcceptedAt), AcceptedBy = i.AcceptedBy?.ToString() ?? "", RevokedAt = Ts(i.RevokedAt), State = i.State,
    };

    private static V1.ProjectJoinRequest Request(ProjectJoinRequestView v) => new()
    {
        Id = v.Request.Id.ToString(), ProjectId = v.Request.ProjectId.ToString(), ProjectName = v.Request.ProjectName, ProjectKey = v.Request.ProjectKey,
        UserId = v.Request.UserId.ToString(), UserName = v.UserName, UserEmail = v.UserEmail, Role = v.Request.Role, Message = v.Request.Message,
        CreatedAt = Timestamp.FromDateTimeOffset(v.Request.CreatedAt), ExpiresAt = Timestamp.FromDateTimeOffset(v.Request.ExpiresAt),
        DecidedAt = Ts(v.Request.DecidedAt), DecidedBy = v.Request.DecidedBy?.ToString() ?? "", State = v.Request.State,
    };

    private static V1.ProjectAccessAuditEntry Audit(ProjectAuditEntry e) => new()
    {
        Id = e.Row.Id.ToString(), ActorId = e.Row.ActorId?.ToString() ?? "", ActorName = e.ActorName, TargetUserId = e.Row.TargetUserId?.ToString() ?? "",
        TargetEmail = e.Row.TargetEmail ?? "", TargetName = e.TargetName, Action = e.Row.Action, Role = e.Row.Role ?? "",
        CreatedAt = Timestamp.FromDateTimeOffset(e.Row.CreatedAt),
    };

    private static Timestamp? Ts(DateTimeOffset? at) => at is { } v ? Timestamp.FromDateTimeOffset(v) : null;

    private static Guid Project(string value) => ProtoIds.Parse(value, "project_id");
}
