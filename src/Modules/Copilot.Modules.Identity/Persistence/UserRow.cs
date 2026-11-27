namespace Copilot.Modules.Identity.Persistence;

public sealed record UserRow(Guid Id, string Email, string Name, bool IsInstanceAdmin, bool AdminDashboard, string Language, string Timezone, string JobTitle, string Instructions,
    Guid? AvatarFileId, DateTimeOffset CreatedAt);
