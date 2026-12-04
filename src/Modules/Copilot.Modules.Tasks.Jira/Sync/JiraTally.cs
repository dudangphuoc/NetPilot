using Copilot.Cqrs;
using Copilot.Modules.Tasks.Jira.Client;

namespace Copilot.Modules.Tasks.Jira.Sync;

public sealed class JiraTally
{
    private const int KeptErrors = 3;
    private readonly List<string> errors = [];

    public int Created { get; private set; }
    public int Updated { get; private set; }
    public int Unchanged { get; private set; }
    public int Failed { get; private set; }
    public string Note { get; set; } = "";

    public string Status => Failed == 0 ? "succeeded" : "partial";

    public JiraOutcome? Last { get; private set; }
    public string LastError { get; private set; } = "";

    public void Count(JiraOutcome outcome)
    {
        Last = outcome;
        if (outcome is JiraOutcome.Created or JiraOutcome.Recreated) Created++;
        else if (outcome == JiraOutcome.Updated) Updated++;
        else Unchanged++;
    }

    public void Fail(string key, Exception e)
    {
        Failed++;
        (Last, LastError) = (null, Describe(e));
        if (errors.Count < KeptErrors) errors.Add($"{key}: {LastError}");
    }

    public void Fail(string key, string reason)
    {
        Failed++;
        (Last, LastError) = (null, reason);
        Report(key, reason);
    }

    public void Report(string key, string reason)
    {
        if (errors.Count < KeptErrors) errors.Add($"{key}: {reason}");
    }

    public string Error(string? fatal = null) =>
        JiraErrors.Cut(string.Join("; ", new[] { fatal ?? "", Note }.Concat(errors).Where(s => s.Length > 0)));

    public static string Describe(Exception e) => e is AppException app ? $"{app.Reason}: {app.Message}" : $"{e.GetType().Name}: {e.Message}";
}
