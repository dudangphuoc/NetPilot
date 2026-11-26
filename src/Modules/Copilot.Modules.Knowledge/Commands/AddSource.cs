using Copilot.Cqrs;
using Copilot.Modules.Files.Storage;
using Copilot.Modules.Identity.Access;
using Copilot.Modules.Knowledge.Ingestion;

namespace Copilot.Modules.Knowledge.Commands;

/// <summary>Add an uploaded file to the workspace knowledge base; it is processed in the background.</summary>
[RequiresPermission("agent.write")]
public sealed record AddSourceCommand(Guid WorkspaceId, Guid FileId) : ICommand<Guid>;

/// <summary>Handles <see cref="AddSourceCommand"/>.</summary>
public sealed class AddSourceCommandHandler(ICurrentUser user, FileStore files, KnowledgeStore store) : ICommandHandler<AddSourceCommand, Guid>
{
    public async ValueTask<Guid> Handle(AddSourceCommand c, CancellationToken ct)
    {
        var userId = user.RequireUser();
        var file = (await files.InfosAsync(userId, [c.FileId], ct)).SingleOrDefault() ?? throw new NotFoundException("FILE_NOT_FOUND", "No such file");
        if (!KnowledgeStore.Indexable(file.MediaType)) throw new InvalidArgumentException("KNOWLEDGE_UNSUPPORTED", $"{file.MediaType} cannot be indexed");
        return await store.EnqueueAsync(c.WorkspaceId, null, file, userId, ct);
    }
}
