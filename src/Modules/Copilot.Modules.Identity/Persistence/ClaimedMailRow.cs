namespace Copilot.Modules.Identity.Persistence;

/// <summary>An outbox mail leased by this node for one send attempt.</summary>
public sealed record ClaimedMailRow(Guid Id, string ToAddress, string Subject, string TextBody, string HtmlBody, int Attempts);
