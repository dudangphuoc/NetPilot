namespace Copilot.Modules.Identity.Users;

public sealed record InactiveUserRow(Guid Id, string Email, string Name, DateTimeOffset? LastSeenAt, DateTimeOffset CreatedAt, int InactiveDays);
