namespace Copilot.Modules.Tasks.Bot;

public sealed record BotRunView(Guid Id, string Kind, string Trigger, string Status, string? RunId, string Answer, string? Error, Guid? ThreadId,
    DateTimeOffset CreatedAt);
