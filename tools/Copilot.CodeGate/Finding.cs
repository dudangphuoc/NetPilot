namespace Copilot.CodeGate;

public sealed record Finding(string Rule, string Key, string Location, string Message)
{
    public string BaselineEntry => $"{Rule} {Key}";
}
