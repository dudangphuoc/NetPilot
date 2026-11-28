namespace Copilot.Modules.Evals.Cases;

/// <summary>Checks an answer and the tools a run called against EvalCriteria; returns the failed rules and how the
/// tool decision went (C-50).</summary>
public static class EvalCheck
{
    /// <summary>Meta tools of the dynamic expert: finding and loading tools is not using one.</summary>
    public static bool IsMeta(string tool) => tool is "tool_search" or "tool_load";

    public static string[] Failures(EvalCriteria c, string answer, IReadOnlyCollection<string> toolsCalled, IReadOnlyList<(string Tool, string Args)>? calls = null)
    {
        var failures = new List<string>();
        failures.AddRange(c.Contains.Where(t => !answer.Contains(t, StringComparison.OrdinalIgnoreCase)).Select(t => $"thiếu \"{t}\""));
        failures.AddRange(c.NotContains.Where(t => answer.Contains(t, StringComparison.OrdinalIgnoreCase)).Select(t => $"không được có \"{t}\""));
        failures.AddRange(c.Tools.Where(t => !toolsCalled.Contains(t)).Select(t => $"không gọi tool {t}"));
        if (c.NoTools) failures.AddRange(toolsCalled.Where(t => !IsMeta(t)).Distinct().Select(t => $"gọi tool không cần: {t}"));
        foreach (var rule in c.Args ?? [])
        {
            var (tool, wants) = ParseArg(rule);
            if (tool.Length == 0) continue;
            var ok = (calls ?? []).Any(x => x.Tool == tool && wants.Any(w => x.Args.Contains(w, StringComparison.OrdinalIgnoreCase)));
            if (!ok) failures.Add($"tham số {tool} thiếu \"{string.Join(" | ", wants)}\"");
        }
        if (answer.Trim().Length == 0) failures.Add("câu trả lời rỗng");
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
