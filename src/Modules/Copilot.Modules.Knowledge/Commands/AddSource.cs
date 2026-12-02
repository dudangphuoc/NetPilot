using Copilot.Cqrs;
using Copilot.Modules.Files.Storage;
using Copilot.Modules.Identity.Access;
using Copilot.Modules.Knowledge.Ingestion;

namespace Copilot.Modules.Knowledge.Commands;

[RequiresPermission("workspace.read")]
public sealed record AddSourceCommand(Guid WorkspaceId, Guid FileId, bool Private = false, bool InstanceWide = false) : ICommand<Guid>;

public sealed class AddSourceCommandHandler(ICurrentUser user, FileStore files, KnowledgeStore store, WorkspaceAuthorizer auth, KnowledgeQuotas quotas) : ICommandHandler<AddSourceCommand, Guid>
{
    public async ValueTask<Guid> Handle(AddSourceCommand c, CancellationToken ct)
    {
        var userId = user.RequireUser();
        if (c.Private && c.InstanceWide) throw new InvalidArgumentException("VALIDATION_FAILED", "private or instance_wide, not both");
        if (c.InstanceWide && !user.IsInstanceAdmin) throw new ForbiddenException("IAM_PERMISSION_DENIED", "Instance admins only");
        if (!c.Private) await auth.RequireAsync(c.WorkspaceId, "knowledge.manage", ct);
        var file = (await files.InfosAsync(userId, [c.FileId], ct)).SingleOrDefault() ?? throw new NotFoundException("FILE_NOT_FOUND", "No such file");
        if (!KnowledgeStore.Indexable(file.MediaType)) throw new InvalidArgumentException("KNOWLEDGE_UNSUPPORTED", $"{file.MediaType} cannot be indexed");
        await quotas.RequireRoomAsync(c.WorkspaceId, ct);
        return await store.EnqueueAsync(c.WorkspaceId, null, file, userId, ct, c.Private ? userId : null, c.InstanceWide);
    }
}
