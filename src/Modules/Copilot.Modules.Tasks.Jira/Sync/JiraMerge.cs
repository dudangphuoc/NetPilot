namespace Copilot.Modules.Tasks.Jira.Sync;

public static class JiraMerge
{
    public static JiraMergeResult Merge(IReadOnlyDictionary<string, string?> baseline, IReadOnlyDictionary<string, string?> local,
        IReadOnlyDictionary<string, string?> remote, string policy, IReadOnlyDictionary<string, JiraConflictValue> pending)
    {
        var result = new JiraMergeResult([], [], new(StringComparer.Ordinal), new(StringComparer.Ordinal));
        foreach (var field in JiraField.All)
        {
            var (b, l, r) = (baseline.GetValueOrDefault(field), local.GetValueOrDefault(field), remote.GetValueOrDefault(field));
            result.Base[field] = b;
            if (l == r) result.Base[field] = r;
            else if (pending.ContainsKey(field) || (l != b && r != b && policy == JiraConflictPolicy.Manual)) result.Conflicts[field] = new(b, l, r);
            else if (r != b && (l == b || policy == JiraConflictPolicy.JiraWins)) Pull(result, field, r);
            else result.Push.Add(field);
        }
        return result;
    }

    private static void Pull(JiraMergeResult result, string field, string? remote)
    {
        result.Pull.Add(field);
        result.Base[field] = remote;
    }
}
