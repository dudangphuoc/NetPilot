using Copilot.Cqrs;
using Copilot.Modules.Identity.Access;

namespace Copilot.Modules.Tasks.Templates;

[Access(AccessKind.Authenticated)]
public sealed record ListTaskProjectTemplatesQuery : IQuery<List<ProjectTemplate>>;

public sealed class ListTaskProjectTemplatesQueryHandler : IQueryHandler<ListTaskProjectTemplatesQuery, List<ProjectTemplate>>
{
    public ValueTask<List<ProjectTemplate>> Handle(ListTaskProjectTemplatesQuery q, CancellationToken ct) => ValueTask.FromResult<List<ProjectTemplate>>([.. ProjectTemplates.All]);
}
