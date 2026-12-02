namespace Copilot.Modules.Knowledge.Connectors;

public sealed record DocumentSync(DocumentOutcome Outcome, Guid? SourceId);
