using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Harness;
using Copilot.Modules.Runs.Queue;
using Copilot.Modules.Tasks.Access;
using Copilot.Modules.Tasks.Persistence;
using Copilot.Security;
using Microsoft.Extensions.AI;

namespace Copilot.Modules.Tasks.Bot;

[Access(AccessKind.Internal)]
public sealed record StartBotRunCommand(Guid WorkspaceId, Guid BotRunId, string? StepNote, string? FailureStatus, string? Failure) : ICommand<bool>;

public sealed class StartBotRunCommandHandler(IWriteSession db, IClock clock, RunQueue queue) : ICommandHandler<StartBotRunCommand, bool>
{
    public async ValueTask<bool> Handle(StartBotRunCommand c, CancellationToken ct)
    {
        var run = await db.BotRunGetAsync(c.WorkspaceId, c.BotRunId, ct) ?? throw new NotFoundException("TASKS_BOT_RUN_NOT_FOUND", "No such bot run");
        var project = await db.BotProjectGetAsync(c.WorkspaceId, run.ProjectId, ct) ?? throw ProjectAccess.NotFound();
        var bot = project.BotUserId ?? throw ProjectAccess.NotFound();
        var thread = project.BotThreadId ?? await CreateThreadAsync(project, bot, ct);
        var prompt = BotPrompts.For(run.Kind, project.Name, c.StepNote, clock.UtcNow);
        var question = Ids.New();
        await db.BotInsertMessageAsync(question, thread, null, "user", prompt, null, clock.UtcNow, ct);
        if (c.Failure is { } failure)
        {
            await db.BotInsertMessageAsync(Ids.New(), thread, question, "assistant", failure, null, clock.UtcNow, ct);
            await db.BotRunUpdateAsync(c.WorkspaceId, run.Id, c.FailureStatus ?? "failed", null, question, Clip(failure), ct);
        }
        else await QueueAsync(project, run, bot, thread, question, prompt, ct);
        await db.BotTouchThreadAsync(c.WorkspaceId, thread, clock.UtcNow, ct);
        return true;
    }

    private async Task QueueAsync(BotProjectRow project, BotRunRow run, Guid bot, Guid thread, Guid question, string prompt, CancellationToken ct)
    {
        var runId = Ids.New().ToString();
        await db.BotInsertThreadRunAsync(runId, thread, question, clock.UtcNow, ct);
        await queue.EnqueueAsync(new RunRequest(BotPrompts.Agent, thread.ToString(), [new ChatMessage(ChatRole.User, prompt)], [], bot.ToString(),
            project.WorkspaceId.ToString(), runId, project.BotModel, ConnectionId: project.BotConnectionId), ct);
        await db.BotRunUpdateAsync(project.WorkspaceId, run.Id, "queued", runId, question, null, ct);
        if (run.JobId is { } job) await db.BotJobSetLastRunAsync(project.WorkspaceId, job, runId, ct);
    }

    private async Task<Guid> CreateThreadAsync(BotProjectRow project, Guid bot, CancellationToken ct)
    {
        var id = Ids.New();
        await db.BotInsertThreadAsync(id, project.WorkspaceId, bot, BotPrompts.Agent, BotPrompts.ThreadTitle, clock.UtcNow, ct);
        await db.BotSetThreadAsync(project.WorkspaceId, project.Id, id, ct);
        return id;
    }

    private static string Clip(string text) => text.Length > 2000 ? text[..2000] : text;
}
