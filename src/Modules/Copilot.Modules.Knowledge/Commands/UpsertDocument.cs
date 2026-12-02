using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Files.Storage;
using Copilot.Modules.Identity.Access;
using Copilot.Modules.Knowledge.Connectors;
using Copilot.Modules.Knowledge.Persistence;

namespace Copilot.Modules.Knowledge.Commands;

[RequiresPermission("workspace.read")]
public sealed record UpsertDocumentCommand(Guid WorkspaceId, Guid ConnectorId, string ExternalId, string Version, string Name, string MediaType, byte[] Content)
    : ICommand<DocumentUpsert>;

public sealed class UpsertDocumentCommandHandler(IReadSession db, ICurrentUser user, WorkspaceAuthorizer auth, ConnectorDocuments documents)
    : ICommandHandler<UpsertDocumentCommand, DocumentUpsert>
{
    public async ValueTask<DocumentUpsert> Handle(UpsertDocumentCommand c, CancellationToken ct)
    {
        if (c.ExternalId.Length is 0 or > 512) throw new InvalidArgumentException("VALIDATION_FAILED", "external_id: 1–512 characters");
        if (c.Version.Length is 0 or > 200) throw new InvalidArgumentException("VALIDATION_FAILED", "version: 1–200 characters");
        if (c.ExternalId.Any(char.IsControl) || c.Version.Any(char.IsControl))
            throw new InvalidArgumentException("VALIDATION_FAILED", "external_id and version: no control characters");
        FileStore.Validate(c.Name, c.Content);
        var connector = await PushConnector.LoadAsync(db, user, auth, c.WorkspaceId, c.ConnectorId, ct);
        var existing = await db.GetConnectorSourceAsync(c.WorkspaceId, connector.Id, c.ExternalId, ct);
        var document = new ConnectorDocument(c.ExternalId, c.Name, MediaTypes.Normalize(c.MediaType.Trim(), c.Name), c.Version, _ => Task.FromResult(c.Content));
        var sync = await documents.SyncAsync(connector, document, existing, ct);
        return sync.Outcome switch
        {
            DocumentOutcome.Added => new(sync.SourceId!.Value, "added"),
            DocumentOutcome.Updated => new(sync.SourceId!.Value, "updated"),
            DocumentOutcome.Unchanged => new(sync.SourceId!.Value, "unchanged"),
            DocumentOutcome.Busy => throw new ConflictException("KNOWLEDGE_SOURCE_BUSY", "The document is being processed; try again shortly"),
            _ => throw new InvalidArgumentException("KNOWLEDGE_UNSUPPORTED", $"{document.MediaType} cannot be indexed"),
        };
    }
}
