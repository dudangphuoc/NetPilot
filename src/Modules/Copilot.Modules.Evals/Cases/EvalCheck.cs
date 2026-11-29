namespace Copilot.Modules.Evals.Cases;

public static class EvalCheck
{
    public static bool IsMeta(string tool) => tool is "tool_search" or "tool_load";

    public static string[] Failures(EvalCriteria c, string answer, IReadOnlyCollection<string> toolsCalled, IReadOnlyList<(string Tool, string Args)>? calls = null)
    {
        var failures = new List<string>();
        failures.AddRange(c.Contains.Where(t => !answer.Contains(t, StringComparison.OrdinalIgnoreCase)).Select(t => $"missing: {t}"));
        failures.AddRange(c.NotContains.Where(t => answer.Contains(t, StringComparison.OrdinalIgnoreCase)).Select(t => $"forbidden: {t}"));
        failures.AddRange(c.Tools.Where(t => !toolsCalled.Contains(t)).Select(t => $"tool-not-called: {t}"));
        if (c.NoTools) failures.AddRange(toolsCalled.Where(t => !IsMeta(t)).Distinct().Select(t => $"tool-not-needed: {t}"));
        foreach (var rule in c.Args ?? [])
        {
            var (tool, wants) = ParseArg(rule);
            if (tool.Length == 0) continue;
            var ok = (calls ?? []).Any(x => x.Tool == tool && wants.Any(w => x.Args.Contains(w, StringComparison.OrdinalIgnoreCase)));
            if (!ok) failures.Add($"args-missing: {tool}: {string.Join(" | ", wants)}");
        }
        if (answer.Trim().Length == 0) failures.Add("empty-answer");
        return [.. failures];
    }

    public static string Decision(EvalCriteria c, IReadOnlyCollection<string> toolsCalled)
    {
        var used = toolsCalled.Where(t => !IsMeta(t)).ToHashSet();
        if (c.Tools.Length > 0) return used.Count == 0 ? "missed" : c.Tools.All(used.Contains) ? "ok" : "wrong";
        if (c.NoTools) return used.Count == 0 ? "ok" : "extra";
        return "none";
    }

    public static (string Tool, string[] Wants) ParseArg(string rule)
    {
        var i = rule.IndexOf(':');
        if (i <= 0) return ("", []);
        return (rule[..i].Trim(), [.. rule[(i + 1)..].Split('|', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)]);
    }
}
