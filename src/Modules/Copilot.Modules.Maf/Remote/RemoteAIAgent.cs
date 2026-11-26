using System.Runtime.CompilerServices;
using System.Text.Json;
using Copilot.Contracts.Plugin.V1;
using Copilot.Maf.Sdk;
using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;

namespace Copilot.Modules.Maf.Remote;

/// <summary>A MAF agent hosted by the runner (C-30), seen by MafLoop as any AIAgent: each pass goes to the runner
/// with the session JSON MafLoop built; model and tool calls come back under a per-pass token.</summary>
public sealed class RemoteAIAgent(IMafRunnerClient runner, RunnerCallbacks callbacks, MafAgentRegistration registration, MafAgentContext context) : AIAgent
{
    private static readonly JsonElement Empty = JsonDocument.Parse("{}").RootElement.Clone();

    public override string? Name => registration.Name;

    protected override ValueTask<AgentSession> CreateSessionCoreAsync(CancellationToken cancellationToken = default) =>
        ValueTask.FromResult<AgentSession>(new RemoteSession(Empty));

    protected override ValueTask<JsonElement> SerializeSessionCoreAsync(AgentSession session, JsonSerializerOptions? jsonSerializerOptions = null,
        CancellationToken cancellationToken = default) => ValueTask.FromResult(((RemoteSession)session).State);

    protected override ValueTask<AgentSession> DeserializeSessionCoreAsync(JsonElement serializedState, JsonSerializerOptions? jsonSerializerOptions = null,
        CancellationToken cancellationToken = default) => ValueTask.FromResult<AgentSession>(new RemoteSession(serializedState.Clone()));

    protected override async Task<AgentResponse> RunCoreAsync(IEnumerable<ChatMessage> messages, AgentSession? session = null, AgentRunOptions? options = null,
        CancellationToken cancellationToken = default)
    {
        var updates = new List<AgentResponseUpdate>();
        await foreach (var u in RunCoreStreamingAsync(messages, session, options, cancellationToken)) updates.Add(u);
        return updates.ToAgentResponse();
    }

    protected override async IAsyncEnumerable<AgentResponseUpdate> RunCoreStreamingAsync(IEnumerable<ChatMessage> messages, AgentSession? session = null,
        AgentRunOptions? options = null, [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        var token = callbacks.Register(context.ChatClient, context.Tools);
        try
        {
            var request = new RunAgentRequest
            {
                CallToken = token, AgentKey = registration.Key, AgentVersion = registration.Version, InputJson = MeaiJson.WriteMessages(messages),
                SessionJson = (session as RemoteSession)?.State.GetRawText() ?? "{}", WorkspaceId = context.WorkspaceId ?? "", UserId = context.UserId ?? "",
            };
            request.Tools.AddRange(context.Tools.OfType<AIFunction>().Select(t => new ToolDeclaration { Name = t.Name, Description = t.Description, JsonSchema = t.JsonSchema.GetRawText() }));
            await foreach (var item in runner.RunAgentAsync(request, cancellationToken))
                if (item.UpdateJson.Length > 0) yield return new AgentResponseUpdate(MeaiJson.ReadUpdate(item.UpdateJson));
        }
        finally { callbacks.Remove(token); }
    }
}
