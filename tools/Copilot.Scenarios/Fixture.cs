using System.Text.Json.Nodes;
using Copilot.Harness;
using Copilot.Harness.Testing;
using Copilot.Security;
using Microsoft.Extensions.AI;

namespace Copilot.Scenarios;

/// <summary>AgentLoop with a scripted model, sample tools and approval required for side effects.</summary>
public sealed class Fixture
{
    public Fixture(ScriptedChatClient model, AgentLimits? limits = null, string instructions = "Bạn là {{agent}}.")
    {
        Model = model;
        Store = new InMemoryRunStore();
        var agent = new AgentDefinition("demo", 1, "trợ lý thử", instructions, new JsonObject(), ["weather_*", "ticket_*", "slow_*"], true, limits ?? new AgentLimits());
        Loop = new AgentLoop(model, new InMemoryAgentCatalog([agent]), new ToolCatalog(SampleTools.All()), [new SideEffectApproval()], [],
            Store, new TemplateRenderer(), new SystemClock(TimeProvider.System));
    }

    public ScriptedChatClient Model { get; }

    public InMemoryRunStore Store { get; }

    public AgentLoop Loop { get; }

    public static RunRequest Ask(string text, params ClientToolSpec[] clientTools) =>
        new("demo", "thread-1", [new ChatMessage(ChatRole.User, text)], clientTools, "user-1");

    public static async Task<List<RunEvent>> Collect(IAsyncEnumerable<RunEvent> events)
    {
        List<RunEvent> all = [];
        await foreach (var e in events) all.Add(e);
        return all;
    }
}
