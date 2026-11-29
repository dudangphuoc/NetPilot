namespace Copilot.Modules.Identity.Persistence;

public sealed record RoleRow(string Name, string Label, bool Builtin, int Position);
