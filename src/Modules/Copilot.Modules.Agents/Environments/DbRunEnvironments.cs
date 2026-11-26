using System.Collections.Concurrent;
using System.Text.Json;
using Copilot.Data;
using Copilot.Harness;
using Copilot.Modules.Agents.Persistence;
using Copilot.Security;
using Microsoft.Extensions.DependencyInjection;

namespace Copilot.Modules.Agents.Environments;

/// <summary>IRunEnvironments from agents.environments, cached 5 s per (workspace, name) so every run and tool call can
/// ask; a save clears the cache entry on this node (other nodes see it within 5 s).</summary>
public sealed class DbRunEnvironments(IServiceScopeFactory scopes, IClock clock) : IRunEnvironments
{
    private readonly ConcurrentDictionary<(Guid, string), (DateTimeOffset At, RunEnvironment Env)> _cache = new();

    public async ValueTask<RunEnvironment> GetAsync(Guid? workspaceId, string name, CancellationToken cancellationToken)
    {
        if (workspaceId is not { } ws || !RunEnvironment.IsKnown(name)) return RunEnvironment.Default(name);
        if (_cache.TryGetValue((ws, name), out var hit) && clock.UtcNow - hit.At < TimeSpan.FromSeconds(5)) return hit.Env;
        await using var scope = scopes.CreateAsyncScope();
        var row = await scope.ServiceProvider.GetRequiredService<IReadSession>().GetEnvironmentAsync(ws, name, cancellationToken);
        var env = ToRun(name, row is null ? new EnvironmentSettings() : Parse(row.Settings));
        _cache[(ws, name)] = (clock.UtcNow, env);
        return env;
    }

    public void Forget(Guid workspaceId, string name) => _cache.TryRemove((workspaceId, name), out _);

    public static EnvironmentSettings Parse(string json) => JsonSerializer.Deserialize(json, EnvironmentsJson.Default.EnvironmentSettings) ?? new();

    public static RunEnvironment ToRun(string name, EnvironmentSettings s) => new(name, s.Agents ?? [], s.Templates ?? [], s.PolicyVersion, s.MaxSteps,
        s.ToolTimeoutSeconds, s.DailyTokenBudget, s.TierModels ?? [], s.Flags ?? []);
}
