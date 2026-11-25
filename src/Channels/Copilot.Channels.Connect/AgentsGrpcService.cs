using System.Text.Json;
using System.Text.Json.Nodes;
using Copilot.Cqrs;
using Copilot.Modules.Agents.Definitions;
using Copilot.Modules.Agents.Templates;
using Google.Protobuf.WellKnownTypes;
using Grpc.Core;
using V1 = Copilot.Contracts.V1;

namespace Copilot.Channels.Connect;

/// <summary>AgentService: maps proto messages to agent commands/queries (no logic here).</summary>
public sealed class AgentsGrpcService(IMediator mediator) : V1.AgentService.AgentServiceBase
{
    public override async Task<V1.SaveDraftResponse> SaveDraft(V1.SaveDraftRequest r, ServerCallContext context)
    {
        var command = new SaveAgentDraftCommand(ProtoIds.Parse(r.WorkspaceId, "workspace_id"), r.Key, r.Name, r.Description, ToSpec(r.Spec ?? new V1.AgentSpec()));
        return new() { Version = await mediator.Send(command, context.CancellationToken) };
    }

    public override async Task<V1.PublishResponse> Publish(V1.PublishRequest r, ServerCallContext context) =>
        new() { Version = await mediator.Send(new PublishAgentCommand(ProtoIds.Parse(r.WorkspaceId, "workspace_id"), r.Key), context.CancellationToken) };

    public override async Task<V1.ListAgentsResponse> ListAgents(V1.ListAgentsRequest r, ServerCallContext context)
    {
        var response = new V1.ListAgentsResponse();
        foreach (var a in await mediator.Query(new ListAgentsQuery(ProtoIds.Parse(r.WorkspaceId, "workspace_id")), context.CancellationToken))
            response.Agents.Add(new V1.AgentSummary
            {
                Key = a.Key, Name = a.Name, PublishedVersion = a.PublishedVersion ?? 0, DraftVersion = a.DraftVersion ?? 0, UpdatedAt = Timestamp.FromDateTimeOffset(a.UpdatedAt),
            });
        return response;
    }

    public override async Task<V1.GetAgentResponse> GetAgent(V1.GetAgentRequest r, ServerCallContext context)
    {
        var v = await mediator.Query(new GetAgentQuery(ProtoIds.Parse(r.WorkspaceId, "workspace_id"), r.Ref), context.CancellationToken);
        var response = new V1.GetAgentResponse
        {
            Key = v.Row.Key, Version = v.Row.Version, State = v.Row.State.ToString().ToLowerInvariant(), Name = v.Row.Name, Description = v.Row.Description, Spec = ToProto(v.Spec),
        };
        if (v.Row.PublishedAt is { } p) response.PublishedAt = Timestamp.FromDateTimeOffset(p);
        return response;
    }

    public override async Task<V1.SaveTemplateResponse> SaveTemplate(V1.SaveTemplateRequest r, ServerCallContext context) =>
        new() { Version = await mediator.Send(new SaveTemplateCommand(ProtoIds.Parse(r.WorkspaceId, "workspace_id"), r.Key, r.Body), context.CancellationToken) };

    public override async Task<V1.ListTemplatesResponse> ListTemplates(V1.ListTemplatesRequest r, ServerCallContext context)
    {
        var response = new V1.ListTemplatesResponse();
        var rows = await mediator.Query(new ListTemplatesQuery(ProtoIds.Parse(r.WorkspaceId, "workspace_id")), context.CancellationToken);
        response.Templates.AddRange(rows.Select(t => new V1.PromptTemplate { Key = t.Key, Version = t.Version, Body = t.Body }));
        return response;
    }

    private static AgentSpec ToSpec(V1.AgentSpec s) => new(s.Instructions, Variables(s.VariablesJson), [.. s.Tools], s.AllowClientTools,
        s.MaxSteps > 0 ? s.MaxSteps : 16, s.ToolTimeoutSeconds > 0 ? s.ToolTimeoutSeconds : 60, s.Tier.Length > 0 ? s.Tier : "standard");

    private static V1.AgentSpec ToProto(AgentSpec s)
    {
        var p = new V1.AgentSpec
        {
            Instructions = s.Instructions, VariablesJson = s.Variables?.ToJsonString() ?? "", AllowClientTools = s.AllowClientTools,
            MaxSteps = s.MaxSteps, ToolTimeoutSeconds = s.ToolTimeoutSeconds, Tier = s.Tier,
        };
        p.Tools.AddRange(s.Tools);
        return p;
    }

    private static JsonObject? Variables(string json)
    {
        if (string.IsNullOrWhiteSpace(json)) return null;
        try { return JsonNode.Parse(json) as JsonObject ?? throw Invalid(); }
        catch (JsonException) { throw Invalid(); }
    }

    private static ValidationException Invalid() => new(new Dictionary<string, string> { ["variables_json"] = "Must be a JSON object" });
}
