using Copilot.Cqrs;
using Copilot.Modules.Files.Storage;
using Copilot.Modules.Tasks.Access;
using Copilot.Modules.Tasks.Reports.Layouts;
using Copilot.Security;

namespace Copilot.Modules.Tasks.Reports.Import;

[Access(AccessKind.Authenticated)]
public sealed record ImportReportLayoutCommand(Guid? ProjectId, Guid FileId) : ICommand<LayoutImportResult>;

public sealed class ImportReportLayoutCommandHandler(LayoutScope scope, FileStore files, LayoutImporter importer)
    : ICommandHandler<ImportReportLayoutCommand, LayoutImportResult>
{
    public const int MaxBytes = 20 * 1024 * 1024;

    public async ValueTask<LayoutImportResult> Handle(ImportReportLayoutCommand c, CancellationToken ct)
    {
        var owner = await scope.RequireAsync(c.ProjectId, ProjectRole.Write, ct);
        var file = await files.GetAsync(owner.UserId, c.FileId, ct);
        if (owner.Project is { } p && file.WorkspaceId is { } ws && ws != p.WorkspaceId) throw new NotFoundException("FILE_NOT_FOUND", $"No file {c.FileId}");
        if (file.Content.Length > MaxBytes) throw LayoutRules.Invalid("file_id", "Files up to 20 MB can be imported");
        return await importer.ImportAsync(owner, file, ct);
    }
}
