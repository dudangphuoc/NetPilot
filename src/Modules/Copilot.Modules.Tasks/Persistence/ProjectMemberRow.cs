namespace Copilot.Modules.Tasks.Persistence;

public sealed record ProjectMemberRow(Guid UserId, string Email, string Name, string Role, DateTimeOffset AddedAt);
