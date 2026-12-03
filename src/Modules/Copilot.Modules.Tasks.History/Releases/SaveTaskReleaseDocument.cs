using Copilot.Cqrs;
using Copilot.Modules.Tasks.Access;
using Copilot.Modules.Tasks.Extensibility;

namespace Copilot.Modules.Tasks.History.Releases;

[RequiresPermission("tasks.write")]
public sealed record SaveTaskReleaseDocumentCommand(Guid WorkspaceId, Guid ReleaseId, string Kind, string Body) : ICommand<ReleaseDocumentRow>;

public sealed class SaveTaskReleaseDocumentCommandHandler(ProjectAccess access, ReleaseDocuments documents)
    : ICommandHandler<SaveTaskReleaseDocumentCommand, ReleaseDocumentRow>
{
    public async ValueTask<ReleaseDocumentRow> Handle(SaveTaskReleaseDocumentCommand c, CancellationToken ct)
    {
        await access.RequireWorkspaceAsync(c.WorkspaceId, ProjectRole.Write, ct);
        return await documents.SaveAsync(c.WorkspaceId, c.ReleaseId, ReleaseDocumentKind.Require(c.Kind), c.Body, "{}", ct);
    }
}
