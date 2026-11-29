namespace Copilot.Cqrs;

public sealed record RequestContext(object Request, string Name, bool IsCommand, string? Permission, Guid? WorkspaceId = null, string Access = "");
