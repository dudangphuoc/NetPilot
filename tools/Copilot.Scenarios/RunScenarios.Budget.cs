using Copilot.Harness;
using Copilot.Harness.Testing;
using Copilot.Modules.Runs.Recording;
using Copilot.Security;
using Microsoft.Extensions.DependencyInjection;

namespace Copilot.Scenarios;

/// <summary>C-33: a run stops once its environment's tokens since 00:00 UTC reach the daily budget; other
/// environments and environments without a budget are not affected.</summary>
public static partial class RunScenarios
{
    private static async Task<string?> Budget(RunsFixture f)
    {
        await f.RunAsync(f.Workspace, f.Erin, ScriptedTurn.Say("tốn token") with { InputTokens = 4_000, OutputTokens = 500 });
        var envs = new FixedEnvironments(name => RunEnvironment.Default(name) with { DailyTokenBudget = name == RunEnvironment.Prod ? 4_000 : 100_000 });
        var gate = new BudgetRunMiddleware(f.Get<IServiceScopeFactory>(), envs, f.Get<IClock>());
        RunCheckpoint Run(string env) => new() { RunId = "budget-" + env, ThreadId = "t", Agent = "ops", WorkspaceId = f.Workspace.ToString(), Environment = env };
        var prod = await gate.BeforeRunAsync(Run(RunEnvironment.Prod), default);
        var dev = await gate.BeforeRunAsync(Run(RunEnvironment.Dev), default);
        var none = await new BudgetRunMiddleware(f.Get<IServiceScopeFactory>(), new FixedEnvironments(RunEnvironment.Default), f.Get<IClock>())
            .BeforeRunAsync(Run(RunEnvironment.Prod), default);
        return Expect(prod is { Continue: false, Code: "ENV_BUDGET_EXCEEDED" }, $"prod over budget must stop: {prod}")
            ?? Expect(dev.Continue, "dev has its own budget")
            ?? Expect(none.Continue, "no budget, no limit");
    }
}
