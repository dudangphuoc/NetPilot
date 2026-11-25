using Copilot.Contracts.V1;
using Copilot.Cqrs;
using Copilot.Modules.Identity.Keys;
using Copilot.Modules.Identity.Workspaces;
using Grpc.Core;

namespace Copilot.Channels.Connect;

/// <summary>IdentityService: maps proto messages to identity commands/queries (no logic here).</summary>
public sealed class IdentityGrpcService(IMediator mediator) : IdentityService.IdentityServiceBase
{
    public override async Task<GetMeResponse> GetMe(GetMeRequest request, ServerCallContext context)
    {
        var me = await mediator.Query(new GetMeQuery(), context.CancellationToken);
        var response = new GetMeResponse
        {
            UserId = me.User.Id.ToString(), Email = me.User.Email, Name = me.User.Name, IsInstanceAdmin = me.User.IsInstanceAdmin,
            KeyWorkspaceId = me.KeyWorkspaceId?.ToString() ?? "",
        };
        response.Workspaces.AddRange(me.Workspaces.Select(w => new Membership { WorkspaceId = w.WorkspaceId.ToString(), Slug = w.Slug, Name = w.Name, Role = w.Role }));
        return response;
    }

    public override async Task<CreateUserResponse> CreateUser(CreateUserRequest request, ServerCallContext context)
    {
        var command = new CreateUserCommand(request.Email, request.Name, request.InitialPassword.Length > 0 ? request.InitialPassword : null);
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
}
