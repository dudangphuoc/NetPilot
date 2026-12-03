namespace Copilot.Modules.Tasks.Extensibility;

public interface ITaskWorkflowTrigger
{
    Task FireAsync(Guid workspaceId, Guid itemId, string trigger, CancellationToken ct);
}
