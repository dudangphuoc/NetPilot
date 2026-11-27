using Copilot.Cqrs;
using Copilot.Modules.Files.Storage;
using Copilot.Modules.Identity.Access;
using Copilot.Modules.Knowledge.Ingestion;

namespace Copilot.Modules.Knowledge.Commands;

/// <summary>Add an uploaded file to the knowledge base, processed in the background (C-41): shared with the workspace
/// (knowledge.manage) or private to the caller (any member; searched only in their chats).</summary>
[RequiresPermission("workspace.read")]
public sealed record AddSourceCommand(Guid WorkspaceId, Guid FileId, bool Private = false) : ICommand<Guid>;

/// <summary>Handles <see cref="AddSourceCommand"/>.</summary>
public sealed class AddSourceCommandHandler(ICurrentUser user, FileStore files, KnowledgeStore store, WorkspaceAuthorizer auth) : ICommandHandler<AddSourceCommand, Guid>
{
    public async ValueTask<Guid> Handle(AddSourceCommand c, CancellationToken ct)
    {
        var userId = user.RequireUser();
        if (!c.Private) await auth.RequireAsync(c.WorkspaceId, "knowledge.manage", ct);
        var file = (await files.InfosAsync(userId, [c.FileId], ct)).SingleOrDefault() ?? throw new NotFoundException("FILE_NOT_FOUND", "No such file");
        if (!KnowledgeStore.Indexable(file.MediaType)) throw new InvalidArgumentException("KNOWLEDGE_UNSUPPORTED", $"{file.MediaType} cannot be indexed");
        return await store.EnqueueAsync(c.WorkspaceId, null, file, userId, ct, c.Private ? userId : null);
    }
}
