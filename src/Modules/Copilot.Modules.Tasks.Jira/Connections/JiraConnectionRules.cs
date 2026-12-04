using System.Text.RegularExpressions;
using Copilot.Cqrs;
using Copilot.Modules.Tasks.Jira.Client;
using Copilot.Modules.Tasks.Jira.Global;
using Copilot.Modules.Tasks.Jira.Sync;

namespace Copilot.Modules.Tasks.Jira.Connections;

public static partial class JiraConnectionRules
{
    public static SetProjectJiraCommand Normalize(SetProjectJiraCommand c, JiraOptions options, DateTimeOffset now)
    {
        var errors = new Dictionary<string, string>();
        var key = ProjectKeyOf(c.JiraProjectKey);
        var next = c with
        {
            JiraProjectKey = key, Jql = WithoutOrder(c.Jql) is { Length: > 0 } jql ? jql : DefaultJql(key), StoryPointField = c.StoryPointField.Trim(),
            IssueType = c.IssueType.Trim() is { Length: > 0 } t ? t : "Task", Cron = c.Cron.Trim() is { Length: > 0 } cron ? cron : JiraSchedule.DefaultCron,
            Timezone = c.Timezone.Trim() is { Length: > 0 } tz ? tz : "UTC",
        };
        Check(errors, "jira_project_key", next.JiraProjectKey.Length == 0 || ProjectKey().IsMatch(next.JiraProjectKey), "Empty or a Jira project key such as ABC");
        Check(errors, "jql", JqlValid(next.Jql), JqlRule);
        Check(errors, "story_point_field", next.StoryPointField.Length == 0 || StoryPoints().IsMatch(next.StoryPointField), "Empty or customfield_<number>");
        Check(errors, "issue_type", next.IssueType.Length <= 60, "At most 60 characters");
        if (errors.Count > 0) throw new ValidationException(errors);
        JiraSchedule.Validate(next.Cron, next.Timezone, now, options.MinIntervalMinutes);
        return next;
    }

    public static SaveGlobalJiraConnectionCommand Normalize(SaveGlobalJiraConnectionCommand c, JiraOptions options)
    {
        var errors = new Dictionary<string, string>();
        var next = c with
        {
            Name = c.Name.Trim(), AuthEmail = c.AuthEmail.Trim(), ApiToken = c.ApiToken?.Trim() is { Length: > 0 } token ? token : null,
            WebhookSecret = c.WebhookSecret?.Trim() is { Length: > 0 } hook ? hook : null,
            PollMinutes = c is { PollMinutes: 0, Id: null } ? JiraSchedule.DefaultPollMinutes : c.PollMinutes,
        };
        Check(errors, "name", next.Name.Length is >= 1 and <= 100, "1–100 characters");
        Check(errors, "auth_email", next.AuthEmail.Length is >= 3 and <= 254 && next.AuthEmail.Contains('@'), "The service account e-mail");
        Check(errors, "api_token", c.Id is not null || next.ApiToken is not null, "Required for a new connection");
        Check(errors, "api_token", next.ApiToken is null || next.ApiToken.Length <= 1000, "At most 1000 characters");
        Check(errors, "webhook_secret", next.WebhookSecret is null || next.WebhookSecret.Length is >= 16 and <= 200, "16–200 characters");
        Check(errors, "poll_minutes", next.PollMinutes is >= 1 and <= 60 || (c.Id is not null && next.PollMinutes == 0), "1–60 minutes");
        if (errors.Count > 0) throw new ValidationException(errors);
        return next with { BaseUrl = JiraSite.Normalize(c.BaseUrl, options.AllowAnyHost) };
    }

    public static string ProjectKeyOf(string text) =>
        text.Trim().ToUpperInvariant() is var key && IssueKey().Match(key) is { Success: true } m ? m.Groups[1].Value : key;

    public static string DefaultJql(string jiraProjectKey) => ProjectKey().IsMatch(jiraProjectKey) ? $"project = \"{jiraProjectKey}\"" : "";

    public static string Jql(string jql) =>
        WithoutOrder(jql) is var clean && JqlValid(clean) ? clean : throw new ValidationException(new Dictionary<string, string> { ["jql"] = JqlRule });

    private const string JqlRule = "1–2000 characters, e.g. project = ABC; may stay empty when the Jira project key is set";

    private static bool JqlValid(string jql) => jql.Length is >= 1 and <= 2000;

    public static string WithoutOrder(string jql) => (OrderBy().Match(jql) is { Success: true } m ? jql[..m.Index] : jql).Trim();

    private static void Check(Dictionary<string, string> errors, string field, bool ok, string message)
    {
        if (!ok) errors.TryAdd(field, message);
    }

    [GeneratedRegex(@"\border\s+by\b", RegexOptions.IgnoreCase)]
    private static partial Regex OrderBy();

    [GeneratedRegex("^([A-Z][A-Z0-9_]{0,19})-[0-9]{1,10}$")]
    private static partial Regex IssueKey();

    [GeneratedRegex("^customfield_[0-9]{1,10}$")]
    private static partial Regex StoryPoints();

    [GeneratedRegex("^[A-Z][A-Z0-9_]{0,19}$")]
    private static partial Regex ProjectKey();
}
