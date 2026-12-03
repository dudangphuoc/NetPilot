using Copilot.Data;
using Copilot.Security;

namespace Copilot.Modules.Tasks.Bot;

public sealed class BotRuns(IWriteSession db, IClock clock, BotPerson bot)
{
    public const string Manual = "manual";
    public const string Schedule = "schedule";

    public async Task<Guid> CreateAsync(Guid workspaceId, Guid projectId, Guid? jobId, string kind, string trigger, Guid? startedBy, CancellationToken ct)
    {
        await bot.EnsureMemberAsync(workspaceId, projectId, ct);
        var id = Ids.New();
        await db.BotRunInsertAsync(id, workspaceId, projectId, jobId, kind, trigger, startedBy, clock.UtcNow, ct);
        await db.BotRunTrimAsync(workspaceId, projectId, ct);
        return id;
    }
}
