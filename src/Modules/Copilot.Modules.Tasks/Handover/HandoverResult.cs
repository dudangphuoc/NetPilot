namespace Copilot.Modules.Tasks.Handover;

public sealed record HandoverResult(List<Guid> Done, List<Guid> Skipped, int ItemsMoved);
