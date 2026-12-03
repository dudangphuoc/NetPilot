namespace Copilot.Modules.Tasks.Persistence;

public sealed record BotAnswerRow(Guid MessageId, string? RunStatus, string? Answer);
