using Copilot.Cqrs;
using Copilot.Modules.Tools.Catalog;
using Copilot.Modules.Tools.Global;
using Grpc.Core;
using V1 = Copilot.Contracts.V1;

namespace Copilot.Channels.Connect;

public sealed class ToolsGrpcService(IMediator mediator, Copilot.Harness.ToolCatalog catalog) : V1.ToolService.ToolServiceBase
{
    public override async Task<V1.ListToolsResponse> ListTools(V1.ListToolsRequest r, ServerCallContext context)
    {
        var response = new V1.ListToolsResponse();
        foreach (var t in await mediator.Query(new ListToolsQuery(ProtoIds.Parse(r.WorkspaceId, "workspace_id")), context.CancellationToken))
            response.Tools.Add(new V1.ToolInfo { Name = t.Name, Description = t.Description, JsonSchema = t.JsonSchema, SideEffect = t.SideEffect, Source = t.Source });
        response.Plugins.AddRange(catalog.Plugins.Select(p => new V1.PluginInfo { Key = p.Key, Name = p.Name, Description = p.Description, Tools = { p.Tools }, Keywords = { p.Keywords } }));
        return response;
    }

    public override async Task<V1.TestToolResponse> TestTool(V1.TestToolRequest r, ServerCallContext context)
    {
        var result = await mediator.Send(new TestToolCommand(ProtoIds.Parse(r.WorkspaceId, "workspace_id"), r.Name, r.ArgumentsJson, r.ConfirmSideEffect), context.CancellationToken);
        return new() { ResultJson = result.ResultJson, IsError = result.IsError, LatencyMs = result.LatencyMs };
    }

    public override async Task<V1.AddMcpServerResponse> AddMcpServer(V1.AddMcpServerRequest r, ServerCallContext context)
    {
        var command = new AddMcpServerCommand(ProtoIds.Parse(r.WorkspaceId, "workspace_id"), r.Name, r.Url, r.Authorization.Length > 0 ? r.Authorization : null);
        return new() { ServerId = (await mediator.Send(command, context.CancellationToken)).ToString() };
    }

    public override async Task<V1.ListMcpServersResponse> ListMcpServers(V1.ListMcpServersRequest r, ServerCallContext context)
    {
        var response = new V1.ListMcpServersResponse();
        var rows = await mediator.Query(new ListMcpServersQuery(ProtoIds.Parse(r.WorkspaceId, "workspace_id")), context.CancellationToken);
        response.Servers.AddRange(rows.Select(s => new V1.McpServer { Id = s.Id.ToString(), Name = s.Name, Url = s.Url, AuthHint = s.AuthHint ?? "" }));
        return response;
    }

    public override async Task<V1.RemoveMcpServerResponse> RemoveMcpServer(V1.RemoveMcpServerRequest r, ServerCallContext context)
    {
        await mediator.Send(new RemoveMcpServerCommand(ProtoIds.Parse(r.WorkspaceId, "workspace_id"), ProtoIds.Parse(r.ServerId, "server_id")), context.CancellationToken);
        return new();
    }

    public override async Task<V1.ListGlobalMcpServersResponse> ListGlobalMcpServers(V1.ListGlobalMcpServersRequest r, ServerCallContext context)
    {
        var response = new V1.ListGlobalMcpServersResponse();
        var rows = await mediator.Query(new ListGlobalMcpServersQuery(), context.CancellationToken);
        response.Servers.AddRange(rows.Select(s => new V1.McpServer { Id = s.Id.ToString(), Name = s.Name, Url = s.Url, AuthHint = s.AuthHint ?? "" }));
        return response;
    }

    public override async Task<V1.SaveGlobalMcpServerResponse> SaveGlobalMcpServer(V1.SaveGlobalMcpServerRequest r, ServerCallContext context)
    {
        var id = await mediator.Send(new SaveGlobalMcpServerCommand(ProtoIds.ParseOptional(r.Id, "id"), r.Name, r.Url,
            r.Authorization.Length > 0 ? r.Authorization : null), context.CancellationToken);
        return new() { ServerId = id.ToString() };
    }

    public override async Task<V1.DeleteGlobalMcpServerResponse> DeleteGlobalMcpServer(V1.DeleteGlobalMcpServerRequest r, ServerCallContext context)
    {
        await mediator.Send(new DeleteGlobalMcpServerCommand(ProtoIds.Parse(r.ServerId, "server_id")), context.CancellationToken);
        return new();
    }

    public override async Task<V1.SetWorkspaceMcpLinksResponse> SetWorkspaceMcpLinks(V1.SetWorkspaceMcpLinksRequest r, ServerCallContext context)
    {
        var ids = await mediator.Send(new SetWorkspaceMcpLinksCommand(ProtoIds.Parse(r.WorkspaceId, "workspace_id"),
            [.. r.ServerIds.Select(id => ProtoIds.Parse(id, "server_ids"))]), context.CancellationToken);
        var response = new V1.SetWorkspaceMcpLinksResponse();
        response.ServerIds.AddRange(ids.Select(id => id.ToString()));
        return response;
    }

    public override async Task<V1.ListWorkspaceMcpLinksResponse> ListWorkspaceMcpLinks(V1.ListWorkspaceMcpLinksRequest r, ServerCallContext context)
    {
        var ids = await mediator.Query(new ListWorkspaceMcpLinksQuery(ProtoIds.Parse(r.WorkspaceId, "workspace_id")), context.CancellationToken);
        var response = new V1.ListWorkspaceMcpLinksResponse();
        response.ServerIds.AddRange(ids.Select(id => id.ToString()));
        return response;
    }
}
