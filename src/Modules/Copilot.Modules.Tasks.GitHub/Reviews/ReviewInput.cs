using System.Text.Json;
using System.Text.RegularExpressions;
using Copilot.Cqrs;

namespace Copilot.Modules.Tasks.GitHub.Reviews;

public static partial class ReviewInput
{
    public static readonly string[] Verdicts = ["approve", "changes", "comment"];

    public static (string Verdict, string Body, string Findings, string Client) Normalize(string verdict, string body, string findings, string client)
    {
        Dictionary<string, string> errors = [];
        var v = verdict.Trim().ToLowerInvariant();
        if (!Verdicts.Contains(v)) errors["verdict"] = "approve | changes | comment";
        if (body.Length > 100_000) errors["body"] = "At most 100 000 characters";
        var f = string.IsNullOrWhiteSpace(findings) ? "[]" : findings.Trim();
        if (!IsFindingList(f)) errors["findings"] = "A JSON array of at most 200 objects (file, line, severity, message)";
        var c = client.Trim().ToLowerInvariant();
        if (!ClientName().IsMatch(c)) errors["client"] = "1 to 40 characters a-z, 0-9, '.', '-'";
        if (errors.Count > 0) throw new ValidationException(errors);
        return (v, body, f, c);
    }

    private static bool IsFindingList(string json)
    {
        if (json.Length > 200_000) return false;
        try
        {
            using var doc = JsonDocument.Parse(json);
            return doc.RootElement.ValueKind == JsonValueKind.Array && doc.RootElement.GetArrayLength() <= 200
                && doc.RootElement.EnumerateArray().All(e => e.ValueKind == JsonValueKind.Object);
        }
        catch (JsonException) { return false; }
    }

    [GeneratedRegex("^[a-z0-9][a-z0-9.-]{0,39}$")]
    private static partial Regex ClientName();
}
