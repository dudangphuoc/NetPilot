namespace Copilot.Modules.Tasks.Persistence;

public sealed record FieldIterationTailRow(int Count, DateOnly? LastEndsOn, int? LastDuration);
