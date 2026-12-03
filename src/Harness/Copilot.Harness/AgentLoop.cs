using System.Text.Json.Nodes;
using System.Runtime.CompilerServices;
using Copilot.Security;
using Microsoft.Extensions.AI;

namespace Copilot.Harness;

public sealed partial class AgentLoop(IChatClient chat, IAgentCatalog agents, ToolCatalog tools, IEnumerable<IToolMiddleware> toolMiddleware,
    IEnumerable<IRunMiddleware> runMiddleware, IRunStore store, ITemplateRenderer renderer, IClock clock, IRunEnvironments? environments = null,
    IRunContextSource? contexts = null) : IAgentEngine
{
    private readonly IToolMiddleware[] _toolMiddleware = [.. toolMiddleware.OrderBy(m => m.Order)];
    private readonly IRunMiddleware[] _runMiddleware = [.. runMiddleware];

    public async IAsyncEnumerable<RunEvent> RunAsync(RunRequest request, [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        var run = new RunCheckpoint
        {
            RunId = request.RunId ?? Guid.CreateVersion7().ToString(), ThreadId = request.ThreadId, Agent = request.Agent, UserId = request.UserId, WorkspaceId = request.WorkspaceId,
            Model = request.Model, ConnectionId = request.ConnectionId, ClientTools = [.. request.ClientTools],
            Environment = request.Environment is { } name && RunEnvironment.IsKnown(name) ? name : RunEnvironment.Prod,
        };
        yield return new RunStarted(run.RunId, ++run.Seq, clock.UtcNow, run.ThreadId, run.Agent);
        var env = await EnvironmentOf(run, cancellationToken);
        var agent = await agents.GetAsync(env.Pin(request.Agent), WorkspaceOf(run), env.Templates, cancellationToken);
        if (agent is not null)
        {
            agent = env.Apply(agent);
            run.AgentVersion = agent.Version;
            run.Model ??= env.TierModels.GetValueOrDefault(agent.Tier);
        }
        var gate = agent is null ? new RunGate(false, "AGENT_NOT_FOUND", $"No agent '{request.Agent}'") : await CheckGatesAsync(run, cancellationToken);
        if (!gate.Continue)
        {
            yield return await FailAsync(run, gate.Code, gate.Message, cancellationToken);
            yield break;
        }
        foreach (var e in Route(agent!, run, request.Input)) yield return e;
        var instructions = RenderInstructions(agent!, run, env);
        run.Messages.AddRange(request.Input);
        var extra = await AttachContextAsync(agent!.Dynamic, run, PatternsOf(agent!, run), cancellationToken);
        run.Messages.Insert(0, new ChatMessage(ChatRole.System, extra.Length > 0 ? instructions + "\n\n" + extra : instructions));
        await store.SaveAsync(run, cancellationToken);
        await foreach (var e in ContinueAsync(run, agent!, cancellationToken)) yield return e;
    }

    private async ValueTask<RunGate> CheckGatesAsync(RunCheckpoint run, CancellationToken ct)
    {
        foreach (var middleware in _runMiddleware)
            if (await middleware.BeforeRunAsync(run, ct) is { Continue: false } closed) return closed;
        return RunGate.Open;
    }

    private ValueTask<RunEnvironment> EnvironmentOf(RunCheckpoint run, CancellationToken ct) =>
        environments?.GetAsync(WorkspaceOf(run), run.Environment, ct) ?? ValueTask.FromResult(RunEnvironment.Default(run.Environment));

    private string RenderInstructions(AgentDefinition agent, RunCheckpoint run, RunEnvironment env)
    {
        var data = agent.Variables.DeepClone().AsObject();
        data["now"] = clock.UtcNow.ToString("O");
        data["agent"] = agent.Name;
        data["user"] = run.UserId;
        data["plugins"] = PluginList();
        data["loaded"] = string.Join(", ", run.LoadedTools);
        data["env"] = new JsonObject { ["name"] = env.Name, ["flags"] = new JsonObject([.. env.Flags.Select(f => KeyValuePair.Create(f.Key, (JsonNode?)f.Value))]) };
        data["profile"] = new JsonObject([.. run.Profile.Select(p => KeyValuePair.Create(p.Key, (JsonNode?)p.Value))]);
        run.Prompt = new PromptSnapshot(agent.Key, agent.Version, agent.InstructionsTemplate,
            [.. (agent.Partials ?? new Dictionary<string, string>()).Select(p => new TemplateUse(p.Key, agent.PartialVersions?.GetValueOrDefault(p.Key) ?? 0, p.Value))]);
        return agent.Partials is { Count: > 0 } partials ? renderer.Render(agent.InstructionsTemplate, data, partials) : renderer.Render(agent.InstructionsTemplate, data);
    }

    private async ValueTask<RunEvent> FailAsync(RunCheckpoint run, string code, string message, CancellationToken ct)
    {
        run.Status = RunStatus.Failed;
        var failed = new RunFailed(run.RunId, ++run.Seq, clock.UtcNow, code, message);
        await store.SaveAsync(run, ct);
        return failed;
    }

    private async ValueTask<RunEvent> FinishAsync(RunCheckpoint run, string reason, CancellationToken ct)
    {
        run.Status = RunStatus.Completed;
        var finished = new RunFinished(run.RunId, ++run.Seq, clock.UtcNow, reason, run.InputTokens, run.OutputTokens);
        await store.SaveAsync(run, ct);
        return finished;
    }
}
