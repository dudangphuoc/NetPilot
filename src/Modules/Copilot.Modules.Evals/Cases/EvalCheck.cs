namespace Copilot.Modules.Evals.Cases;

/// <summary>Checks an answer and the tools a run called against EvalCriteria; returns the failed rules.</summary>
public static class EvalCheck
{
    public static string[] Failures(EvalCriteria c, string answer, IReadOnlyCollection<string> toolsCalled)
    {
        var failures = new List<string>();
        failures.AddRange(c.Contains.Where(t => !answer.Contains(t, StringComparison.OrdinalIgnoreCase)).Select(t => $"thiếu \"{t}\""));
        failures.AddRange(c.NotContains.Where(t => answer.Contains(t, StringComparison.OrdinalIgnoreCase)).Select(t => $"không được có \"{t}\""));
        failures.AddRange(c.Tools.Where(t => !toolsCalled.Contains(t)).Select(t => $"không gọi tool {t}"));
        if (answer.Trim().Length == 0) failures.Add("câu trả lời rỗng");
        return [.. failures];
    }
}
