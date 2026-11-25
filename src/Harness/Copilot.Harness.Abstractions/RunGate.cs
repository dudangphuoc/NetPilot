namespace Copilot.Harness;

/// <summary>Result of a run middleware: continue, or stop the run with an error code.</summary>
public sealed record RunGate(bool Continue, string Code = "", string Message = "")
{
    public static RunGate Open { get; } = new(true);
}
