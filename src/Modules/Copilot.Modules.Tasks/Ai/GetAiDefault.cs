using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Identity.Access;
using Copilot.Modules.Tasks.Extensibility;

namespace Copilot.Modules.Tasks.Ai;

[Access(AccessKind.Authenticated)]
public sealed record GetAiDefaultQuery : IQuery<AiDefaultRow>;

public sealed class GetAiDefaultQueryHandler(IReadSession db, IntegrationsAdmin admin) : IQueryHandler<GetAiDefaultQuery, AiDefaultRow>
{
    public async ValueTask<AiDefaultRow> Handle(GetAiDefaultQuery q, CancellationToken ct)
    {
        await admin.RequireAsync(ct);
        return await db.AiDefaultGetAsync(ct) ?? new AiDefaultRow(null, null);
    }
}
