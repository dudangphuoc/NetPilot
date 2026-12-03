using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Identity.Access;
using Copilot.Modules.Tasks.Extensibility;
using Copilot.Modules.Tasks.Persistence;
using Copilot.Modules.Tasks.Policies;

namespace Copilot.Modules.Tasks.Journal;

[RequiresPermission("tasks.write")]
public sealed record AddTaskWorklogCommand(Guid WorkspaceId, Guid ItemId, int Seconds, DateTimeOffset StartedAt, string Note) : ICommand<Guid>;

public sealed class AddTaskWorklogCommandHandler(IWriteSession db, ICurrentUser user, TaskPolicies policies, TaskJournal journal)
    : ICommandHandler<AddTaskWorklogCommand, Guid>
{
    public const int MinSeconds = 60;
    public const int MaxSeconds = 30 * 24 * 3600;

    public async ValueTask<Guid> Handle(AddTaskWorklogCommand c, CancellationToken ct)
    {
        await policies.RequireEnabledAsync(c.WorkspaceId, TaskFeatures.Core, ct);
        var note = c.Note.Trim();
        if (c.Seconds is < MinSeconds or > MaxSeconds)
            throw new ValidationException(new Dictionary<string, string> { ["seconds"] = $"{MinSeconds}–{MaxSeconds} seconds" });
        if (note.Length > TaskJournal.MaxNote)
            throw new ValidationException(new Dictionary<string, string> { ["note"] = $"at most {TaskJournal.MaxNote} characters" });
        var item = await db.GetItemAsync(c.WorkspaceId, c.ItemId, ct) ?? throw new NotFoundException("TASKS_ITEM_NOT_FOUND", "No such task");
        var person = user.UserId is { } u ? await db.FindPersonByUserAsync(c.WorkspaceId, u, ct) : null;
        return await journal.AddWorklogAsync(item, person, c.Seconds, c.StartedAt.ToUniversalTime(), note, ct);
    }
}
