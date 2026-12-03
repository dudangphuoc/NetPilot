namespace Copilot.Modules.Tasks.Templates;

public sealed record TemplateView(string Name, string Layout, string? Filter = null, string? StartField = null, string? TargetField = null);
