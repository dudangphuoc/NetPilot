using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Identity.Access;
using Copilot.Modules.Tasks.Access;
using Copilot.Modules.Tasks.Persistence;

namespace Copilot.Modules.Tasks.Bot;

[Access(AccessKind.Authenticated)]
public sealed record ListProjectBotRunsQuery(Guid ProjectId) : IQuery<List<BotRunView>>;

public sealed class ListProjectBotRunsQueryHandler(IReadSession db, ProjectAccess access) : IQueryHandler<ListProjectBotRunsQuery, List<BotRunView>>
{
    public async ValueTask<List<BotRunView>> Handle(ListProjectBotRunsQuery q, CancellationToken ct)
    {
        var p = await access.RequireAsync(q.ProjectId, ProjectRole.Read, ct);
        var runs = await db.BotRunListAsync(p.WorkspaceId, p.Id, ct);
        var thread = (await db.BotProjectGetAsync(p.WorkspaceId, p.Id, ct))?.BotThreadId;
        Guid[] messages = [.. runs.Where(r => r.MessageId is not null).Select(r => r.MessageId!.Value)];
        var answers = thread is { } t && messages.Length > 0
            ? (await db.BotRunAnswersAsync(p.WorkspaceId, t, messages, ct)).ToDictionary(a => a.MessageId)
            : [];
        return [.. runs.Select(r => View(r, r.MessageId is { } m ? answers.GetValueOrDefault(m) : null, thread))];
    }

    private static BotRunView View(BotRunRow r, BotAnswerRow? a, Guid? thread) =>
        new(r.Id, r.Kind, r.Trigger, r.Status == "queued" && a?.RunStatus is { } s ? s : r.Status, r.RunId, a?.Answer ?? "", r.Error, thread, r.CreatedAt);
}
