using Copilot.Contracts.V1;
using Copilot.Cqrs;
using Copilot.Modules.Identity.Keys;
using Copilot.Modules.Identity.Profile;
using Google.Protobuf.WellKnownTypes;
using Copilot.Modules.Identity.Workspaces;
using Microsoft.Extensions.DependencyInjection;
using Grpc.Core;

namespace Copilot.Channels.Connect;

public sealed partial class IdentityGrpcService(IMediator mediator) : IdentityService.IdentityServiceBase
{
    public override async Task<GetMeResponse> GetMe(GetMeRequest request, ServerCallContext context)
    {
        var me = await mediator.Query(new GetMeQuery(), context.CancellationToken);
        var response = new GetMeResponse
        {
            UserId = me.User.Id.ToString(), Email = me.User.Email, Name = me.User.Name, IsInstanceAdmin = me.User.IsInstanceAdmin,
            KeyWorkspaceId = me.KeyWorkspaceId?.ToString() ?? "", Language = me.User.Language, Timezone = me.User.Timezone, JobTitle = me.User.JobTitle,
            Instructions = me.User.Instructions, AvatarUrl = me.User.AvatarFileId is { } a ? $"/files/{a}" : "", CreatedAt = Timestamp.FromDateTimeOffset(me.User.CreatedAt),
            AdminDashboard = me.User.AdminDashboard || me.User.IsInstanceAdmin,
            HostWorkspace = Hosts(context).SlugFor(context.GetHttpContext().Request.Host.Value ?? ""), BaseDomain = Hosts(context).BaseDomain,
            IntegrationsAdmin = await mediator.Query(new Copilot.Modules.Identity.Users.GetMyIntegrationsAdminQuery(), context.CancellationToken),
        };
        foreach (var w in me.Workspaces)
        {
            var m = new Membership { WorkspaceId = w.WorkspaceId.ToString(), Slug = w.Slug, Name = w.Name, Role = w.Role };
            m.Permissions.AddRange(me.User.IsInstanceAdmin ? Copilot.Modules.Identity.Access.Permissions.Catalog : me.Permissions.GetValueOrDefault(w.Role, []));
            response.Workspaces.Add(m);
        }
        return response;
    }

    public override async Task<UpdateProfileResponse> UpdateProfile(UpdateProfileRequest r, ServerCallContext context)
    {
        await mediator.Send(new UpdateProfileCommand(r.Name, r.Language, r.Timezone, r.JobTitle, r.Instructions, ProtoIds.ParseOptional(r.AvatarFileId, "avatar_file_id")),
            context.CancellationToken);
        return new UpdateProfileResponse();
    }

    public override async Task<ListMySessionsResponse> ListMySessions(ListMySessionsRequest r, ServerCallContext context)
    {
        var mine = await mediator.Query(new ListMySessionsQuery(), context.CancellationToken);
        var response = new ListMySessionsResponse();
        response.Sessions.AddRange(mine.Sessions.Select(s => new UserSession
        {
            Id = s.Id.ToString(), UserAgent = s.UserAgent, CreatedAt = Timestamp.FromDateTimeOffset(s.CreatedAt), LastSeenAt = Timestamp.FromDateTimeOffset(s.LastSeenAt),
            ExpiresAt = Timestamp.FromDateTimeOffset(s.ExpiresAt), Current = s.Id == mine.Current,
        }));
        return response;
    }

    public override async Task<RevokeMySessionResponse> RevokeMySession(RevokeMySessionRequest r, ServerCallContext context)
    {
        await mediator.Send(new RevokeMySessionCommand(ProtoIds.Parse(r.Id, "id")), context.CancellationToken);
        return new RevokeMySessionResponse();
    }

    public override async Task<CreateUserResponse> CreateUser(CreateUserRequest request, ServerCallContext context)
    {
        var command = new CreateUserCommand(request.Email, request.Name, request.InitialPassword.Length > 0 ? request.InitialPassword : null, request.IsInstanceAdmin,
            request.AdminDashboard);
        return new CreateUserResponse { UserId = (await mediator.Send(command, context.CancellationToken)).ToString() };
    }

    public override async Task<CreateWorkspaceResponse> CreateWorkspace(CreateWorkspaceRequest request, ServerCallContext context) =>
        new() { WorkspaceId = (await mediator.Send(new CreateWorkspaceCommand(request.Slug, request.Name), context.CancellationToken)).ToString() };

    public override async Task<SetMemberRoleResponse> SetMemberRole(SetMemberRoleRequest request, ServerCallContext context) =>
        new() { UserId = (await mediator.Send(new SetMemberRoleCommand(ProtoIds.Parse(request.WorkspaceId, "workspace_id"), request.Email, request.Role), context.CancellationToken)).ToString() };

    public override async Task<ListMembersResponse> ListMembers(ListMembersRequest request, ServerCallContext context)
    {
        var response = new ListMembersResponse();
        var rows = await mediator.Query(new ListMembersQuery(ProtoIds.Parse(request.WorkspaceId, "workspace_id")), context.CancellationToken);
        response.Members.AddRange(rows.Select(m => new Member { UserId = m.UserId.ToString(), Email = m.Email, Name = m.Name, Role = m.Role }));
        return response;
    }

    public override async Task<CreateApiKeyResponse> CreateApiKey(CreateApiKeyRequest request, ServerCallContext context)
    {
        var key = await mediator.Send(new CreateApiKeyCommand(request.Name, ProtoIds.ParseOptional(request.KeyWorkspaceId, "key_workspace_id")), context.CancellationToken);
        return new CreateApiKeyResponse { KeyId = key.Id.ToString(), Token = key.Token };
    }

    public override async Task<ListApiKeysResponse> ListApiKeys(ListApiKeysRequest request, ServerCallContext context)
    {
        var response = new ListApiKeysResponse();
        response.Keys.AddRange((await mediator.Query(new ListApiKeysQuery(), context.CancellationToken)).Select(IdentityMapper.ToProto));
        return response;
    }

    public override async Task<RevokeApiKeyResponse> RevokeApiKey(RevokeApiKeyRequest request, ServerCallContext context)
    {
        await mediator.Send(new RevokeApiKeyCommand(ProtoIds.Parse(request.KeyId, "key_id")), context.CancellationToken);
        return new RevokeApiKeyResponse();
    }

    public override async Task<CreateEmbedKeyResponse> CreateEmbedKey(CreateEmbedKeyRequest request, ServerCallContext context)
    {
        var command = new CreateEmbedKeyCommand(ProtoIds.Parse(request.WorkspaceId, "workspace_id"), request.Agent, request.Name, [.. request.AllowedOrigins], request.RatePerMinute);
        var key = await mediator.Send(command, context.CancellationToken);
        return new CreateEmbedKeyResponse { KeyId = key.Id.ToString(), Token = key.Token };
    }

    public override async Task<ListEmbedKeysResponse> ListEmbedKeys(ListEmbedKeysRequest request, ServerCallContext context)
    {
        var response = new ListEmbedKeysResponse();
        var rows = await mediator.Query(new ListEmbedKeysQuery(ProtoIds.Parse(request.WorkspaceId, "workspace_id")), context.CancellationToken);
        response.Keys.AddRange(rows.Select(IdentityMapper.ToProto));
        return response;
    }

    public override async Task<RevokeEmbedKeyResponse> RevokeEmbedKey(RevokeEmbedKeyRequest request, ServerCallContext context)
    {
        await mediator.Send(new RevokeEmbedKeyCommand(ProtoIds.Parse(request.WorkspaceId, "workspace_id"), ProtoIds.Parse(request.KeyId, "key_id")), context.CancellationToken);
        return new RevokeEmbedKeyResponse();
    }

    public override async Task<GetMcpClientResponse> GetMcpClient(GetMcpClientRequest r, ServerCallContext context)
    {
        var client = await mediator.Query(new Copilot.Modules.Identity.OAuth.GetMcpClientQuery(r.ClientId), context.CancellationToken);
        var response = new GetMcpClientResponse { Name = client.Name };
        response.RedirectUris.AddRange(client.RedirectUris);
        return response;
    }

    public override async Task<AuthorizeMcpClientResponse> AuthorizeMcpClient(AuthorizeMcpClientRequest r, ServerCallContext context) => new()
    {
        RedirectUrl = await mediator.Send(new Copilot.Modules.Identity.OAuth.AuthorizeMcpClientCommand(r.ClientId, r.RedirectUri, r.CodeChallenge, r.State,
            ProtoIds.ParseOptional(r.WorkspaceId, "workspace_id"), r.Allow), context.CancellationToken),
    };

    public override async Task<ListUsersResponse> ListUsers(ListUsersRequest r, ServerCallContext context)
    {
        var response = new ListUsersResponse();
        response.Users.AddRange((await mediator.Query(new Copilot.Modules.Identity.Users.ListUsersQuery(), context.CancellationToken)).Select(ToSummary));
        return response;
    }

    public override async Task<SetUserAdminDashboardResponse> SetUserAdminDashboard(SetUserAdminDashboardRequest r, ServerCallContext context)
    {
        await mediator.Send(new Copilot.Modules.Identity.Users.SetUserAdminDashboardCommand(ProtoIds.Parse(r.UserId, "user_id"), r.AdminDashboard), context.CancellationToken);
        return new SetUserAdminDashboardResponse();
    }

    public override async Task<GetUserResponse> GetUser(GetUserRequest r, ServerCallContext context)
    {
        var d = await mediator.Query(new Copilot.Modules.Identity.Users.GetUserDetailQuery(ProtoIds.Parse(r.UserId, "user_id")), context.CancellationToken);
        var response = new GetUserResponse { User = ToSummary(d.User) };
        response.Workspaces.AddRange(d.Workspaces.Select(w => new Membership { WorkspaceId = w.WorkspaceId.ToString(), Slug = w.Slug, Name = w.Name, Role = w.Role }));
        return response;
    }

    public override async Task<UpdateUserResponse> UpdateUser(UpdateUserRequest r, ServerCallContext context)
    {
        await mediator.Send(new Copilot.Modules.Identity.Users.UpdateUserCommand(ProtoIds.Parse(r.UserId, "user_id"), r.Name, r.Email, r.IsInstanceAdmin, r.AdminDashboard),
            context.CancellationToken);
        return new UpdateUserResponse();
    }

    public override async Task<SetUserDisabledResponse> SetUserDisabled(SetUserDisabledRequest r, ServerCallContext context)
    {
        await mediator.Send(new Copilot.Modules.Identity.Users.SetUserDisabledCommand(ProtoIds.Parse(r.UserId, "user_id"), r.Disabled), context.CancellationToken);
        return new SetUserDisabledResponse();
    }

    public override async Task<ResetUserPasswordResponse> ResetUserPassword(ResetUserPasswordRequest r, ServerCallContext context)
    {
        await mediator.Send(new Copilot.Modules.Identity.Users.ResetUserPasswordCommand(ProtoIds.Parse(r.UserId, "user_id"), r.Password), context.CancellationToken);
        return new ResetUserPasswordResponse();
    }

    public override async Task<DeleteUserResponse> DeleteUser(DeleteUserRequest r, ServerCallContext context)
    {
        await mediator.Send(new Copilot.Modules.Identity.Users.DeleteUserCommand(ProtoIds.Parse(r.UserId, "user_id")), context.CancellationToken);
        return new DeleteUserResponse();
    }

    private static UserSummary ToSummary(Copilot.Modules.Identity.Persistence.UserAdminRow u) => new()
    {
        UserId = u.Id.ToString(), Email = u.Email, Name = u.Name, IsInstanceAdmin = u.IsInstanceAdmin, AdminDashboard = u.AdminDashboard || u.IsInstanceAdmin,
        CreatedAt = Timestamp.FromDateTimeOffset(u.CreatedAt), DisabledAt = u.DisabledAt is { } d ? Timestamp.FromDateTimeOffset(d) : null,
        LastSeenAt = u.LastSeenAt is { } l ? Timestamp.FromDateTimeOffset(l) : null, Workspaces = u.Workspaces, Status = u.Status,
        IntegrationsAdmin = u.IntegrationsAdmin,
    };

    public override async Task<ListPendingUsersResponse> ListPendingUsers(ListPendingUsersRequest r, ServerCallContext context)
    {
        var response = new ListPendingUsersResponse();
        response.Users.AddRange((await mediator.Query(new Copilot.Modules.Identity.Users.ListPendingUsersQuery(), context.CancellationToken)).Select(ToSummary));
        return response;
    }

    public override async Task<ApproveUserResponse> ApproveUser(ApproveUserRequest r, ServerCallContext context) => new()
    {
        WorkspaceId = (await mediator.Send(new Copilot.Modules.Identity.Users.ApproveUserCommand(ProtoIds.Parse(r.UserId, "user_id")), context.CancellationToken))
            .ToString(),
    };

    public override async Task<RejectUserResponse> RejectUser(RejectUserRequest r, ServerCallContext context)
    {
        await mediator.Send(new Copilot.Modules.Identity.Users.RejectUserCommand(ProtoIds.Parse(r.UserId, "user_id")), context.CancellationToken);
        return new RejectUserResponse();
    }

    public override async Task<SetIntegrationsAdminResponse> SetIntegrationsAdmin(SetIntegrationsAdminRequest r, ServerCallContext context)
    {
        await mediator.Send(new Copilot.Modules.Identity.Users.SetIntegrationsAdminCommand(ProtoIds.Parse(r.UserId, "user_id"), r.Value), context.CancellationToken);
        return new SetIntegrationsAdminResponse();
    }

    public override async Task<ListWorkspacesResponse> ListWorkspaces(ListWorkspacesRequest r, ServerCallContext context)
    {
        var hosts = Hosts(context);
        var response = new ListWorkspacesResponse { BaseDomain = hosts.BaseDomain };
        response.Workspaces.AddRange((await mediator.Query(new ListWorkspacesAdminQuery(), context.CancellationToken)).Select(w => new WorkspaceSummary
        {
            WorkspaceId = w.Id.ToString(), Slug = w.Slug, Name = w.Name, CreatedAt = Timestamp.FromDateTimeOffset(w.CreatedAt), Members = w.Members, Owners = w.Owners,
            Url = hosts.UrlFor(w.Slug),
        }));
        return response;
    }

    public override async Task<UpdateWorkspaceResponse> UpdateWorkspace(UpdateWorkspaceRequest r, ServerCallContext context)
    {
        await mediator.Send(new UpdateWorkspaceCommand(ProtoIds.Parse(r.WorkspaceId, "workspace_id"), r.Slug.Trim().ToLowerInvariant(), r.Name), context.CancellationToken);
        return new UpdateWorkspaceResponse();
    }

    public override async Task<DeleteWorkspaceResponse> DeleteWorkspace(DeleteWorkspaceRequest r, ServerCallContext context)
    {
        await mediator.Send(new DeleteWorkspaceCommand(ProtoIds.Parse(r.WorkspaceId, "workspace_id")), context.CancellationToken);
        return new DeleteWorkspaceResponse();
    }

    private static WorkspaceHosts Hosts(ServerCallContext context) => context.GetHttpContext().RequestServices.GetRequiredService<WorkspaceHosts>();

    public override async Task<RemoveMemberResponse> RemoveMember(RemoveMemberRequest r, ServerCallContext context)
    {
        await mediator.Send(new RemoveMemberCommand(ProtoIds.Parse(r.WorkspaceId, "workspace_id"), ProtoIds.Parse(r.UserId, "user_id")), context.CancellationToken);
        return new RemoveMemberResponse();
    }

    public override async Task<CreateInviteResponse> CreateInvite(CreateInviteRequest r, ServerCallContext context) => new()
    {
        Code = await mediator.Send(new Copilot.Modules.Identity.Invites.CreateInviteCommand(ProtoIds.Parse(r.WorkspaceId, "workspace_id"), r.Role,
            r.Days, r.MaxUses > 0 ? r.MaxUses : null, r.Email.Length > 0 ? r.Email : null), context.CancellationToken),
    };

    public override async Task<ListInvitesResponse> ListInvites(ListInvitesRequest r, ServerCallContext context)
    {
        var response = new ListInvitesResponse();
        response.Invites.AddRange((await mediator.Query(new Copilot.Modules.Identity.Invites.ListInvitesQuery(ProtoIds.Parse(r.WorkspaceId, "workspace_id")),
            context.CancellationToken)).Select(i => new WorkspaceInvite
        {
            Code = i.Code, Role = i.Role, CreatedBy = i.CreatedBy.ToString(), CreatedAt = Timestamp.FromDateTimeOffset(i.CreatedAt),
            ExpiresAt = i.ExpiresAt is { } e ? Timestamp.FromDateTimeOffset(e) : null, MaxUses = i.MaxUses ?? 0, Uses = i.Uses,
            RevokedAt = i.RevokedAt is { } v ? Timestamp.FromDateTimeOffset(v) : null,
        }));
        return response;
    }

    public override async Task<RevokeInviteResponse> RevokeInvite(RevokeInviteRequest r, ServerCallContext context)
    {
        await mediator.Send(new Copilot.Modules.Identity.Invites.RevokeInviteCommand(ProtoIds.Parse(r.WorkspaceId, "workspace_id"), r.Code), context.CancellationToken);
        return new RevokeInviteResponse();
    }

    public override async Task<AcceptInviteResponse> AcceptInvite(AcceptInviteRequest r, ServerCallContext context)
    {
        var i = await mediator.Send(new Copilot.Modules.Identity.Invites.AcceptInviteCommand(r.Code), context.CancellationToken);
        return new AcceptInviteResponse { WorkspaceId = i.WorkspaceId.ToString(), WorkspaceName = i.WorkspaceName, WorkspaceSlug = i.WorkspaceSlug };
    }

    public override async Task<GetRoleMatrixResponse> GetRoleMatrix(GetRoleMatrixRequest r, ServerCallContext context)
    {
        var m = await mediator.Query(new Copilot.Modules.Identity.RoleMatrixAdmin.GetRoleMatrixQuery(), context.CancellationToken);
        var response = new GetRoleMatrixResponse();
        response.Catalog.AddRange(m.Catalog);
        foreach (var role in m.Roles)
        {
            var info = new RoleInfo { Name = role.Name, Label = role.Label, Builtin = role.Builtin };
            info.Permissions.AddRange(m.Grants.GetValueOrDefault(role.Name, []));
            response.Roles.Add(info);
        }
        return response;
    }

    public override async Task<SetRolePermissionResponse> SetRolePermission(SetRolePermissionRequest r, ServerCallContext context)
    {
        await mediator.Send(new Copilot.Modules.Identity.RoleMatrixAdmin.SetRolePermissionCommand(r.Role, r.Permission, r.Granted), context.CancellationToken);
        return new SetRolePermissionResponse();
    }

    public override async Task<CreateRoleResponse> CreateRole(CreateRoleRequest r, ServerCallContext context)
    {
        await mediator.Send(new Copilot.Modules.Identity.RoleMatrixAdmin.CreateRoleCommand(r.Name.Trim(), r.Label, r.CopyFrom.Length > 0 ? r.CopyFrom : null),
            context.CancellationToken);
        return new CreateRoleResponse();
    }

    public override async Task<DeleteRoleResponse> DeleteRole(DeleteRoleRequest r, ServerCallContext context)
    {
        await mediator.Send(new Copilot.Modules.Identity.RoleMatrixAdmin.DeleteRoleCommand(r.Name), context.CancellationToken);
        return new DeleteRoleResponse();
    }

    public override async Task<GetWorkspaceProfileResponse> GetWorkspaceProfile(GetWorkspaceProfileRequest r, ServerCallContext context)
    {
        var p = await mediator.Query(new Copilot.Modules.Identity.About.GetWorkspaceProfileQuery(ProtoIds.Parse(r.WorkspaceId, "workspace_id")),
            context.CancellationToken);
        return new GetWorkspaceProfileResponse { Profile = p is null ? null : ToProto(p) };
    }

    public override async Task<UpdateWorkspaceProfileResponse> UpdateWorkspaceProfile(UpdateWorkspaceProfileRequest r, ServerCallContext context)
    {
        var p = r.Profile ?? throw new InvalidArgumentException("VALIDATION_FAILED", "profile is required");
        await mediator.Send(new Copilot.Modules.Identity.About.UpdateWorkspaceProfileCommand(ProtoIds.Parse(p.WorkspaceId, "profile.workspace_id"),
            p.AssistantName, p.CreatorName, p.CreatorTitle, p.About, p.WebsiteUrl, p.RepoUrl, p.ContactEmail, p.ShowOnLanding,
            [.. p.Sections.Select(x => new Copilot.Modules.Identity.About.ProfileSectionInput(x.Title, x.Body))]), context.CancellationToken);
        return new UpdateWorkspaceProfileResponse();
    }

    public override async Task<GetLandingProfileResponse> GetLandingProfile(GetLandingProfileRequest r, ServerCallContext context)
    {
        var p = await mediator.Query(new Copilot.Modules.Identity.About.GetLandingProfileQuery(), context.CancellationToken);
        return new GetLandingProfileResponse { Profile = p is null ? null : ToProto(p) };
    }

    private static WorkspaceProfile ToProto(Copilot.Modules.Identity.About.WorkspaceProfile p)
    {
        var o = new WorkspaceProfile
        {
            WorkspaceId = p.Row.WorkspaceId.ToString(), AssistantName = p.Row.AssistantName, CreatorName = p.Row.CreatorName,
            CreatorTitle = p.Row.CreatorTitle, About = p.Row.About, WebsiteUrl = p.Row.WebsiteUrl, RepoUrl = p.Row.RepoUrl,
            ContactEmail = p.Row.ContactEmail, ShowOnLanding = p.Row.ShowOnLanding, UpdatedAt = Timestamp.FromDateTimeOffset(p.Row.UpdatedAt),
        };
        o.Sections.AddRange(p.Sections.Select(x => new ProfileSection { Title = x.Title, Body = x.Body }));
        return o;
    }
}
