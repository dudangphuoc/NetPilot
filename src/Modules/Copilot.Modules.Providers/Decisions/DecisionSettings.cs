namespace Copilot.Modules.Providers.Decisions;

/// <summary>Providers:Decision:CharsPerToken for the pre-send state estimate; 2.5 is below the 2.65 measured for
/// Vietnamese (S12) because TypeSafe does not publish its tokenizer.</summary>
public sealed record DecisionSettings(double CharsPerToken = 2.5);
