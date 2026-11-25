namespace Copilot.Modules.Identity.Persistence;

public sealed record MemberRow(Guid UserId, string Email, string Name, string Role, DateTimeOffset CreatedAt);
