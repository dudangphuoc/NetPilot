using System.Globalization;
using Copilot.Cqrs;
using Copilot.Modules.Tasks.Items;
using Copilot.Modules.Tasks.People;
using Copilot.Modules.Tasks.Persistence;
using Copilot.Modules.Tasks.Sprints;

namespace Copilot.Modules.Tasks.Plugin;

public static class ProjectTaskRefs
{
    public const string None = "none";

    public static async Task<ItemRow> TaskAsync(IMediator m, ProjectDetailRow p, string task, CancellationToken ct)
    {
        var value = task.Trim();
        if (value.Length == 0) throw Invalid("task", "Pass a task id or key");
        var item = Guid.TryParse(value, out var id)
            ? await m.Query(new GetTaskItemQuery(p.WorkspaceId, id), ct)
            : await m.Query(new GetTaskItemByKeyQuery(p.WorkspaceId, value), ct);
        return item.ProjectId == p.Id ? item : throw new NotFoundException("TASKS_ITEM_NOT_FOUND", "No such task");
    }

    public static async Task<Guid?> PersonAsync(IMediator m, ProjectDetailRow p, Guid user, string value, CancellationToken ct)
    {
        var v = value.Trim();
        var people = await m.Query(new ListTaskPeopleQuery(p.WorkspaceId), ct);
        var found = string.Equals(v, "me", StringComparison.OrdinalIgnoreCase)
            ? people.FirstOrDefault(x => x.UserId == user)
            : people.FirstOrDefault(x => x.Id.ToString() == v || string.Equals(x.Email, v, StringComparison.OrdinalIgnoreCase)
                || string.Equals(x.DisplayName, v, StringComparison.OrdinalIgnoreCase) || string.Equals(x.GithubLogin, v, StringComparison.OrdinalIgnoreCase));
        return found?.Id ?? throw Invalid("assignee", $"No person '{v}' in this project; use me, a person id, an email or a display name");
    }

    public static async Task<Guid> IterationAsync(IMediator m, ProjectDetailRow p, string value, CancellationToken ct)
    {
        var v = value.Trim();
        var sprints = await m.Query(new ListTaskSprintsQuery(p.WorkspaceId, p.Id, true), ct);
        var found = sprints.FirstOrDefault(s => s.Id.ToString() == v || string.Equals(s.Name, v, StringComparison.OrdinalIgnoreCase));
        return found?.Id ?? throw Invalid("iteration", $"No iteration '{v}'; known: {string.Join(", ", sprints.Select(s => s.Name))}");
    }

    public static int? Minutes(string value, string name)
    {
        var v = value.Trim();
        if (string.Equals(v, None, StringComparison.OrdinalIgnoreCase)) return null;
        return int.TryParse(v, NumberStyles.None, CultureInfo.InvariantCulture, out var n) && n is >= 0 and <= 1_000_000
            ? n : throw Invalid(name, "Expected whole minutes, or none");
    }

    public static bool IsNone(string value) => string.Equals(value.Trim(), None, StringComparison.OrdinalIgnoreCase);

    public static string[] List(string csv) => TaskToolRunner.Labels(csv) ?? [];

    public static ValidationException Invalid(string key, string message) => new(new Dictionary<string, string> { [key] = message });
}
