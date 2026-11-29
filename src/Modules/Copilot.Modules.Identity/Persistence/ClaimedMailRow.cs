namespace Copilot.Modules.Identity.Persistence;

public sealed record ClaimedMailRow(Guid Id, string ToAddress, string Subject, string TextBody, string HtmlBody, int Attempts);
