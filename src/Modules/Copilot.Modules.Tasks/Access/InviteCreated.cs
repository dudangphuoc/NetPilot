namespace Copilot.Modules.Tasks.Access;

public sealed record InviteCreated(Guid InviteId, string Link, bool Mailed);
