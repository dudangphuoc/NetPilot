namespace Copilot.Modules.Tasks.Jira.Sync;

public sealed record JiraJournal(IReadOnlyList<JiraComment> Comments, bool CommentsComplete, IReadOnlyList<JiraWorklog> Worklogs, bool WorklogsComplete);
