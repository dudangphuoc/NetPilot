using Copilot.Cqrs;

namespace Copilot.Modules.Tasks.History.Timeline;

public static class HistoryKinds
{
    public const string Plan = "plan";
    public const string Decision = "decision";
    public const string Note = "note";
    public const string Release = "release.published";
    public const int MaxBody = 100_000;

    public static readonly string[] Manual = [Plan, Decision, Note];
    public static readonly string[] Bases = [Plan, Decision, Note, "task", "pr", "review", "merge", "release"];

    public static bool IsManual(string kind) => Manual.Contains(kind);

    public static bool IsKnown(string kind)
    {
        var dot = kind.IndexOf('.');
        var head = dot < 0 ? kind : kind[..dot];
        var tail = dot < 0 ? "" : kind[(dot + 1)..];
        return Bases.Contains(head) && (dot < 0 || tail.Length is > 0 and <= 40 && tail.All(c => c is >= 'a' and <= 'z' or '_'));
    }

    public static string RequireManual(string kind)
    {
        var k = kind.Trim().ToLowerInvariant();
        return IsManual(k) ? k : throw new ValidationException(new Dictionary<string, string> { ["kind"] = "One of plan, decision, note" });
    }

    public static string RequireBody(string body)
    {
        var b = body.Trim();
        return b.Length is > 0 and <= MaxBody ? b : throw new ValidationException(new Dictionary<string, string> { ["body"] = "1–100 000 characters" });
    }
}
