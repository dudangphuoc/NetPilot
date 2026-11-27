using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Runs.Persistence;

namespace Copilot.Modules.Runs.Threads;

/// <summary>A workspace's 👍/👎 votes (Admin Dashboard S-13); Rating 0 = both.</summary>
[RequiresPermission("run.read")]
public sealed record ListFeedbackQuery(Guid WorkspaceId, int Rating, int Limit = 100) : IQuery<List<FeedbackRow>>;

/// <summary>Handles <see cref="ListFeedbackQuery"/>.</summary>
public sealed class ListFeedbackQueryHandler(IReadSession db) : IQueryHandler<ListFeedbackQuery, List<FeedbackRow>>
{
    public async ValueTask<List<FeedbackRow>> Handle(ListFeedbackQuery q, CancellationToken ct) =>
        await db.ListFeedbackAsync(q.WorkspaceId, q.Rating is 1 or -1 ? (short)q.Rating : null, Math.Clamp(q.Limit, 1, 500), ct);
}
