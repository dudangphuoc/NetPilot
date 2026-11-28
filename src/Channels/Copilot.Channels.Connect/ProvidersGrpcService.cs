using Copilot.Cqrs;
using Copilot.Modules.Providers.Connections;
using Copilot.Modules.Providers.Connectors;
using Grpc.Core;
using V1 = Copilot.Contracts.V1;

namespace Copilot.Channels.Connect;

/// <summary>ProviderService: maps proto messages to provider commands/queries (no logic here).</summary>
public sealed class ProvidersGrpcService(IMediator mediator) : V1.ProviderService.ProviderServiceBase
{
    public override async Task<V1.CreateConnectionResponse> CreateConnection(V1.CreateConnectionRequest r, ServerCallContext context)
    {
        var command = new CreateConnectionCommand(ProvidersMapper.Owner(r.Owner), ProtoIds.ParseOptional(r.WorkspaceId, "workspace_id"), r.Name,
            ProvidersMapper.Protocol(r.Protocol), ProvidersMapper.Type(r.Type), r.Endpoint, r.ApiKey, r.DefaultModel);
        return new() { ConnectionId = (await mediator.Send(command, context.CancellationToken)).ToString() };
    }

    public override async Task<V1.ListConnectionsResponse> ListConnections(V1.ListConnectionsRequest r, ServerCallContext context)
    {
        var response = new V1.ListConnectionsResponse();
        var rows = await mediator.Query(new ListConnectionsQuery(ProtoIds.ParseOptional(r.WorkspaceId, "workspace_id")), context.CancellationToken);
        response.Connections.AddRange(rows.Select(ProvidersMapper.ToProto));
        return response;
    }

    public override async Task<V1.ListMyModelsResponse> ListMyModels(V1.ListMyModelsRequest r, ServerCallContext context)
    {
        var rows = await mediator.Query(new ListMyModelsQuery(ProtoIds.ParseOptional(r.WorkspaceId, "workspace_id")), context.CancellationToken);
        var response = new V1.ListMyModelsResponse();
        response.Models.AddRange(rows.Select(m => new V1.ModelChoice
        {
            Model = m.Model, Tier = m.Tier, Connection = m.Connection, Owner = m.OwnerKind.ToString().ToLowerInvariant(),
        }));
        return response;
    }

    public override async Task<V1.TransferConnectionResponse> TransferConnection(V1.TransferConnectionRequest r, ServerCallContext context)
    {
        await mediator.Send(new TransferConnectionCommand(ProtoIds.Parse(r.ConnectionId, "connection_id"), ProvidersMapper.Owner(r.Owner),
            ProtoIds.ParseOptional(r.WorkspaceId, "workspace_id")), context.CancellationToken);
        return new V1.TransferConnectionResponse();
    }

    public override async Task<V1.RotateConnectionKeyResponse> RotateConnectionKey(V1.RotateConnectionKeyRequest r, ServerCallContext context)
    {
        await mediator.Send(new RotateConnectionKeyCommand(ProtoIds.Parse(r.ConnectionId, "connection_id"), r.ApiKey), context.CancellationToken);
        return new();
    }

    public override async Task<V1.DeleteConnectionResponse> DeleteConnection(V1.DeleteConnectionRequest r, ServerCallContext context)
    {
        await mediator.Send(new DeleteConnectionCommand(ProtoIds.Parse(r.ConnectionId, "connection_id")), context.CancellationToken);
        return new();
    }

    public override async Task<V1.TestConnectionResponse> TestConnection(V1.TestConnectionRequest r, ServerCallContext context)
    {
        var t = await mediator.Query(new TestConnectionQuery(ProtoIds.Parse(r.ConnectionId, "connection_id")), context.CancellationToken);
        return new() { Ok = t.Ok, Code = t.Code, Message = t.Message, LatencyMs = t.LatencyMs };
    }

    public override async Task<V1.UpsertModelResponse> UpsertModel(V1.UpsertModelRequest r, ServerCallContext context)
    {
        await mediator.Send(new UpsertModelCommand(ProtoIds.Parse(r.ConnectionId, "connection_id"), r.Model, r.Tier,
            r.MaxStateTokens > 0 ? r.MaxStateTokens : null, r.RpmLimit > 0 ? r.RpmLimit : null, r.Available,
            r.HasInputPrice ? (decimal)r.InputPrice : null, r.HasOutputPrice ? (decimal)r.OutputPrice : null), context.CancellationToken);
        return new();
    }

    public override async Task<V1.SetByokPolicyResponse> SetByokPolicy(V1.SetByokPolicyRequest r, ServerCallContext context)
    {
        await mediator.Send(new SetByokPolicyCommand(ProtoIds.Parse(r.WorkspaceId, "workspace_id"), r.AllowUserKeys, r.AllowInstanceFallback), context.CancellationToken);
        return new();
    }

    public override async Task<V1.ListUsageResponse> ListUsage(V1.ListUsageRequest r, ServerCallContext context)
    {
        var since = r.Since?.ToDateTimeOffset() ?? DateTimeOffset.MinValue;
        var rows = await mediator.Query(new ListUsageQuery(ProtoIds.Parse(r.ConnectionId, "connection_id"), since), context.CancellationToken);
        var response = new V1.ListUsageResponse();
        response.Minutes.AddRange(rows.Select(ProvidersMapper.ToProto));
        return response;
    }

    public override async Task<V1.DecideResponse> Decide(V1.DecideRequest r, ServerCallContext context) =>
        ProvidersMapper.ToProto(await mediator.Query(new DecideQuery(ProtoIds.ParseOptional(r.WorkspaceId, "workspace_id"), ProvidersMapper.ToRequest(r)), context.CancellationToken));

    public override async Task<V1.ListConnectorsResponse> ListConnectors(V1.ListConnectorsRequest r, ServerCallContext context)
    {
        var response = new V1.ListConnectorsResponse();
        response.Connectors.AddRange((await mediator.Query(new ListConnectorsQuery(), context.CancellationToken)).Select(c => new V1.Connector
        {
            Kind = c.Kind, Available = c.Available, ConnectionId = c.ConnectionId?.ToString() ?? "", Account = c.Account,
        }));
        return response;
    }

    public override async Task<V1.StartGitHubLoginResponse> StartGitHubLogin(V1.StartGitHubLoginRequest r, ServerCallContext context)
    {
        var s = await mediator.Send(new StartGitHubLoginCommand(), context.CancellationToken);
        return new()
        {
            LoginId = s.LoginId.ToString(), UserCode = s.UserCode, VerificationUri = s.VerificationUri, IntervalSeconds = s.IntervalSeconds,
            ExpiresAt = Google.Protobuf.WellKnownTypes.Timestamp.FromDateTimeOffset(s.ExpiresAt),
        };
    }

    public override async Task<V1.PollGitHubLoginResponse> PollGitHubLogin(V1.PollGitHubLoginRequest r, ServerCallContext context)
    {
        var p = await mediator.Send(new PollGitHubLoginCommand(ProtoIds.Parse(r.LoginId, "login_id")), context.CancellationToken);
        return new() { Status = (V1.LoginStatus)((int)p.Status + 1), ConnectionId = p.ConnectionId?.ToString() ?? "", Account = p.Account };
    }
}
