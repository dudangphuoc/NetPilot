using Copilot.Cqrs;

namespace Copilot.Modules.Tasks.Reports.Layouts;

[Access(AccessKind.Authenticated)]
public sealed record ListReportLayoutPresetsQuery : IQuery<IReadOnlyList<LayoutPreset>>;

public sealed class ListReportLayoutPresetsQueryHandler : IQueryHandler<ListReportLayoutPresetsQuery, IReadOnlyList<LayoutPreset>>
{
    public ValueTask<IReadOnlyList<LayoutPreset>> Handle(ListReportLayoutPresetsQuery q, CancellationToken ct) => ValueTask.FromResult(LayoutPresets.List());
}
