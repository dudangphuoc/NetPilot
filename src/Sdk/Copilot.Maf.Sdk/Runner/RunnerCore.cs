using System.Runtime.CompilerServices;
using System.Text.Json;
using Copilot.Contracts.Plugin.V1;
using Microsoft.Extensions.AI;

namespace Copilot.Maf.Sdk.Runner;

/// <summary>MAF runner logic without gRPC (C-30): per pass, builds the agent with a host-backed chat client and host
/// tools needing approval, restores the session MafLoop sent and streams the agent's updates back.</summary>
public sealed class RunnerCore(IReadOnlyList<RunnerAgent> agents, IHostCalls host, IServiceProvider services)
{
    public const string Kind = "maf_runner";

    public HandshakeResponse Handshake() => new()
    {
        Kind = Kind, Version = typeof(RunnerCore).Assembly.GetName().Version?.ToString() ?? "1",
        Capabilities = { "maf:" + (typeof(Microsoft.Agents.AI.AIAgent).Assembly.GetName().Version?.ToString() ?? "?") },
    };

    public ListAgentsResponse ListAgents()
    {
        var response = new ListAgentsResponse();
        foreach (var a in agents)
        {
            var info = new AgentInfo { Key = a.Key, Version = a.Version.ToString(System.Globalization.CultureInfo.InvariantCulture), Name = a.Name };
            info.Tools.AddRange(a.Tools);
            response.Agents.Add(info);
        }
        return response;
    }

    public async IAsyncEnumerable<RunAgentResponse> RunAsync(RunAgentRequest request, [EnumeratorCancellation] CancellationToken ct)
    {
        var found = agents.Where(a => a.Key == request.AgentKey && (request.AgentVersion == 0 || a.Version == request.AgentVersion)).MaxBy(a => a.Version)
            ?? throw new KeyNotFoundException($"No runner agent '{request.AgentKey}@{request.AgentVersion}'");
        var tools = request.Tools.Select(d => (AITool)new ApprovalRequiredAIFunction(new HostFunction(host, request.CallToken, d))).ToList();
        var context = new MafAgentContext(new HostChatClient(host, request.CallToken), tools, services, NullIfEmpty(request.WorkspaceId), NullIfEmpty(request.UserId));
        var agent = found.Create(context);
        using var state = JsonDocument.Parse(request.SessionJson.Length > 0 ? request.SessionJson : "{}");
        var session = await agent.DeserializeSessionAsync(state.RootElement.Clone(), cancellationToken: ct);
        await foreach (var u in agent.RunStreamingAsync(MeaiJson.ReadMessages(request.InputJson), session, cancellationToken: ct))
        {
            var update = new ChatResponseUpdate(u.Role, u.Contents) { MessageId = u.MessageId, ResponseId = u.ResponseId, CreatedAt = u.CreatedAt };
            yield return new RunAgentResponse { UpdateJson = MeaiJson.WriteUpdate(update) };
        }
    }

    private static string? NullIfEmpty(string s) => s.Length == 0 ? null : s;
}
