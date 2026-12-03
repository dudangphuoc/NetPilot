namespace Copilot.Modules.Tasks.Reports.Summary;

public static class SummaryGuard
{
    public const string Rejected = "SUMMARY_REJECTED";

    private static readonly char[] Edges = ['.', ',', ';', ':', '!', '?', '(', ')', '[', ']', '"', '\'', '“', '”', '‘', '’', '*', '_', '`'];

    public static bool Accepts(string summary, string facts) =>
        summary.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)
            .Select(t => t.Trim(Edges))
            .Where(t => t.Any(char.IsAsciiDigit))
            .All(t => facts.Contains(t, StringComparison.Ordinal));
}
