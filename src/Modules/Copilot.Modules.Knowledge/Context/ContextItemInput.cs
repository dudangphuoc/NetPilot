namespace Copilot.Modules.Knowledge.Context;

public sealed record ContextItemInput(Guid PackId, Guid? ItemId, string Path, string? Kind, string? Title, string? Summary, string Content, Guid ActorId,
    Guid? ConnectorId = null, string? ExternalVersion = null);
