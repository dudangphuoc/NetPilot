using System.Text.Json.Nodes;
using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Identity.Access;
using Copilot.Modules.Tasks.Persistence;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Copilot.Modules.Tasks.Bot;

public sealed class BotRunner(IServiceScopeFactory scopes, IEnumerable<IBotJobStep> steps, ILogger<BotRunner> log)
{
    public async Task ExecuteAsync(Guid workspaceId, Guid botRunId, CancellationToken ct)
    {
        var (run, project, settings) = await LoadAsync(workspaceId, botRunId, ct);
        if (run is null || project?.BotUserId is not { } bot) return;
        if (project.BotConnectionId is null || project.BotModel is not { Length: > 0 })
        {
            await StartAsync(new StartBotRunCommand(workspaceId, botRunId, null, "missing_provider", BotPrompts.MissingProvider), ct);
            return;
        }
        string? note = null;
        if (steps.FirstOrDefault(s => s.Kind == run.Kind) is { } step)
        {
            try { note = await StepAsync(step, bot, new BotStepInput(workspaceId, project.Id, settings), ct); }
            catch (Exception e) when (e is not OperationCanceledException)
            {
                log.LogWarning(e, "bot step {Kind} of project {Project} failed", run.Kind, project.Id);
                await StartAsync(new StartBotRunCommand(workspaceId, botRunId, null, "failed", e is AppException app ? $"{app.Reason}: {app.Message}" : e.Message), ct);
                return;
            }
        }
        await StartAsync(new StartBotRunCommand(workspaceId, botRunId, note, null, null), ct);
    }

    private async Task<(BotRunRow? Run, BotProjectRow? Project, JsonObject Settings)> LoadAsync(Guid workspaceId, Guid botRunId, CancellationToken ct)
    {
        await using var scope = scopes.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<IReadSession>();
        var run = await db.BotRunGetAsync(workspaceId, botRunId, ct);
        if (run is null) return (null, null, []);
        var project = await db.BotProjectGetAsync(workspaceId, run.ProjectId, ct);
        var raw = await db.BotJobSettingsAsync(workspaceId, run.ProjectId, run.Kind, ct);
        return (run, project, raw is { Length: > 0 } && JsonNode.Parse(raw) is JsonObject o ? o : []);
    }

    private async Task<string> StepAsync(IBotJobStep step, Guid bot, BotStepInput input, CancellationToken ct)
    {
        await using var scope = scopes.CreateAsyncScope();
        scope.ServiceProvider.GetRequiredService<CurrentUser>().SignIn(bot, false, input.WorkspaceId);
        return await step.RunAsync(scope.ServiceProvider.GetRequiredService<IMediator>(), input, ct);
    }

    private async Task StartAsync(StartBotRunCommand command, CancellationToken ct)
    {
        await using var scope = scopes.CreateAsyncScope();
        scope.ServiceProvider.GetRequiredService<CurrentUser>().AsSystem();
        await scope.ServiceProvider.GetRequiredService<IMediator>().Send(command, ct);
    }
}
