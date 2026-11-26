using Copilot.Maf.Sdk;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Copilot.Modules.Maf.Remote;

/// <summary>Registers the runner's agents in MafRegistry (key, version, tool patterns) once the runner answers, then
/// re-reads the list every minute so plugins added later appear without restarting the host.</summary>
public sealed class RunnerAgentLoader(IMafRunnerClient runner, RunnerCallbacks callbacks, MafRegistry registry, ILogger<RunnerAgentLoader> log) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var delay = TimeSpan.FromSeconds(5);
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                var hello = await runner.HandshakeAsync(stoppingToken);
                var added = await LoadAsync(stoppingToken);
                if (added > 0) log.LogInformation("MAF runner {Version}: {Count} agent(s) registered", hello.Version, added);
                delay = TimeSpan.FromMinutes(1);
            }
            catch (Exception e) when (e is not OperationCanceledException) { log.LogWarning("MAF runner not reachable: {Error}", e.Message); }
            await Task.Delay(delay, stoppingToken);
        }
    }

    public async Task<int> LoadAsync(CancellationToken ct)
    {
        var added = 0;
        foreach (var a in (await runner.ListRunnerAgentsAsync(ct)).Agents)
        {
            var version = int.TryParse(a.Version, out var v) ? v : 1;
            MafAgentRegistration? reg = null;
            reg = new MafAgentRegistration(a.Key, version, a.Name.Length > 0 ? a.Name : a.Key, [.. a.Tools], ctx => new RemoteAIAgent(runner, callbacks, reg!, ctx), Remote: true);
            if (registry.TryAdd(reg)) added++;
        }
        return added;
    }
}
