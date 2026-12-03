namespace Copilot.Modules.Tasks.GitHub.Persistence;

public sealed record DeliveryRow(Guid Id, string Event, string Payload, int Attempts, Guid? WorkspaceId, Guid? GlobalConnectionId);
