namespace Copilot.Harness;

/// <summary>Typed question kinds (TypeSafe primitives): Choice picks one option, Score is the expected level of an
/// ordered rubric, Noul is the probability (0–1) that a yes/no statement is true.</summary>
public enum DecisionKind { Choice, Score, Noul }
