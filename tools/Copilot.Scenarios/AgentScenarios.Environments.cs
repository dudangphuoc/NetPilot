using Copilot.Cqrs;
using Copilot.Harness;
using Copilot.Harness.Testing;
using Copilot.Modules.Agents.Environments;
using Microsoft.Extensions.AI;

namespace Copilot.Scenarios;

/// <summary>S-06 / C-33: dev and prod pin agent versions and limits; builders change dev, admins change and promote
/// prod; pins are validated; runs follow their environment.</summary>
public static partial class AgentScenarios
{
    private static async Task<string?> Environments(AgentsFixture f)
    {
        await Save(f, "env-bot", Spec("Bản V1 beta={{env.flags.beta}}"));
        await Publish(f, "env-bot");
        await Save(f, "env-bot", Spec("Bản V2"));
        await Publish(f, "env-bot");
        var dev = new EnvironmentSettings(Agents: new() { ["env-bot"] = 1 }, MaxSteps: 3, Flags: new() { ["beta"] = "on" });
        await f.As(f.Carol, m => m.Send(new SaveEnvironmentCommand(f.Workspace, "dev", dev)).AsTask());
        var builderProd = await Throws<ForbiddenException>(() => f.As(f.Carol, m => m.Send(new SaveEnvironmentCommand(f.Workspace, "prod", dev)).AsTask()));
        var viewerDev = await Throws<ForbiddenException>(() => f.As(f.Dave, m => m.Send(new SaveEnvironmentCommand(f.Workspace, "dev", dev)).AsTask()));
        var badPin = await Throws<ValidationException>(() => f.As(f.Carol, m => m.Send(new SaveEnvironmentCommand(f.Workspace, "dev",
            dev with { Agents = new() { ["env-bot"] = 9 } })).AsTask()));
        var badName = await Throws<InvalidArgumentException>(() => f.As(f.Carol, m => m.Send(new SaveEnvironmentCommand(f.Workspace, "staging", dev)).AsTask()));
        var devRun = await Prompt(f, "dev");
        var prodRun = await Prompt(f, "prod");
        var promoteBuilder = await Throws<ForbiddenException>(() => f.As(f.Carol, m => m.Send(new PromoteEnvironmentCommand(f.Workspace)).AsTask()));
        var prod = await f.As(f.Ada, m => m.Send(new PromoteEnvironmentCommand(f.Workspace)).AsTask());
        var afterPromote = await Prompt(f, "prod");
        var view = await f.As(f.Dave, m => m.Query(new GetEnvironmentsQuery(f.Workspace)).AsTask());
        var devState = view.Environments.Single(e => e.Name == "dev");
        return Expect(builderProd is not null && viewerDev is not null, "prod needs workspace.manage, dev needs agent.write")
            ?? Expect(badPin?.Metadata.ContainsKey("agents.env-bot") == true, "a pin to an unpublished version was accepted")
            ?? Expect(badName?.Reason == "ENV_UNKNOWN", "unknown environment accepted")
            ?? Expect(devRun.Prompt.Contains("Bản V1", StringComparison.Ordinal) && devRun.Version == 1 && devRun.Prompt.Contains("beta=on", StringComparison.Ordinal),
                $"dev run: v{devRun.Version} '{devRun.Prompt}'")
            ?? Expect(prodRun.Prompt.Contains("Bản V2", StringComparison.Ordinal) && prodRun.Version == 2, $"prod before promote: v{prodRun.Version}")
            ?? Expect(promoteBuilder is not null, "a builder promoted to prod")
            ?? Expect(prod.Agents?["env-bot"] == 1 && prod.MaxSteps == 3 && prod.PolicyVersion == 3, "promoted prod must pin dev's effective values")
            ?? Expect(afterPromote.Prompt.Contains("Bản V1", StringComparison.Ordinal) && afterPromote.Version == 1, $"prod after promote: v{afterPromote.Version}")
            ?? Expect(devState.Effective.Agents?["env-bot"] == 1 && devState.Effective.Agents.ContainsKey("support") && devState.Settings.Agents?.Count == 1,
                "effective view: pins plus latest for the rest");
    }

    /// <summary>One run of env-bot in an environment: its system prompt and the agent version it used.</summary>
    private static async Task<(string Prompt, int Version)> Prompt(AgentsFixture f, string environment)
    {
        var model = new ScriptedChatClient(ScriptedTurn.Say("ok"));
        var events = await Fixture.Collect(f.Loop(model).RunAsync(new RunRequest("env-bot", "t-env-" + environment, [new ChatMessage(ChatRole.User, "hi")], [],
            f.Carol.ToString(), f.Workspace.ToString(), Environment: environment), default));
        var runId = events.OfType<RunStarted>().Single().RunId;
        var run = await f.Store.LoadAsync(runId, default);
        return (model.Requests[0].Messages[0].Text, run!.AgentVersion);
    }
}
