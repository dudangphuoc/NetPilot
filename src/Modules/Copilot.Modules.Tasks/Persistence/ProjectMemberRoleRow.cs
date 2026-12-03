namespace Copilot.Modules.Tasks.Persistence;

public sealed record ProjectMemberRoleRow(Guid UserId, string Role, DateTimeOffset AddedAt);
