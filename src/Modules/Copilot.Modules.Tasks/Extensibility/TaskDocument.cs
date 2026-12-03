namespace Copilot.Modules.Tasks.Extensibility;

public sealed record TaskDocument(Guid WorkspaceId, string Title, string Html, string Css);
