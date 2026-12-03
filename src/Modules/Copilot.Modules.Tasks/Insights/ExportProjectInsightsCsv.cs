using Copilot.Cqrs;
using Copilot.Modules.Files.Storage;
using Copilot.Modules.Identity.Access;
using Copilot.Modules.Tasks.Access;
using Copilot.Modules.Tasks.Fields;
using Copilot.Modules.Tasks.Persistence;

namespace Copilot.Modules.Tasks.Insights;

[Access(AccessKind.Authenticated)]
public sealed record ExportProjectInsightsCsvCommand(Guid ProjectId, string Kind, string? GroupBy, Guid? IterationId, DateOnly? From, DateOnly? To)
    : ICommand<InsightsCsvFile>;

public sealed class ExportProjectInsightsCsvCommandHandler(ProjectAccess access, ProjectInsights insights, FileStore files, ICurrentUser user)
    : ICommandHandler<ExportProjectInsightsCsvCommand, InsightsCsvFile>
{
    public async ValueTask<InsightsCsvFile> Handle(ExportProjectInsightsCsvCommand c, CancellationToken ct)
    {
        var project = await access.RequireAsync(c.ProjectId, ProjectRole.Read, ct);
        var content = await BuildAsync(project, c, ct);
        var name = $"{project.Key.ToLowerInvariant()}-{c.Kind}.csv";
        var stored = await files.SaveAsync(user.UserId ?? project.CreatedBy, project.WorkspaceId, name, "text/csv", content, "generated", ct);
        return new InsightsCsvFile(stored.Id, stored.Name, content);
    }

    private async Task<byte[]> BuildAsync(ProjectDetailRow project, ExportProjectInsightsCsvCommand c, CancellationToken ct) => c.Kind switch
    {
        "burnup" => InsightsCsv.Burnup(await insights.BurnupAsync(project, c.From, c.To, ct)),
        "iterations" => InsightsCsv.Iterations(await insights.IterationsAsync(project, c.IterationId, ct)),
        "breakdown" => InsightsCsv.Breakdown(await insights.BreakdownAsync(project, c.GroupBy, ct)),
        _ => throw FieldRules.Invalid("kind", "One of burnup, iterations, breakdown"),
    };
}
