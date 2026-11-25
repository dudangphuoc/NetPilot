namespace Copilot.Modules.Identity.Persistence;

public sealed record UserRow(Guid Id, string Email, string Name, bool IsInstanceAdmin);
