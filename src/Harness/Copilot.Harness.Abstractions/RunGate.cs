namespace Copilot.Harness;

public sealed record RunGate(bool Continue, string Code = "", string Message = "")
{
    public static RunGate Open { get; } = new(true);
}
