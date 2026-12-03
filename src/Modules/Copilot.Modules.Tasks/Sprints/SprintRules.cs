using Copilot.Cqrs;

namespace Copilot.Modules.Tasks.Sprints;

public static class SprintRules
{
    public const string Planned = "planned";
    public const string Active = "active";
    public const string Closed = "closed";

    public static (string Name, string State) Normalize(string name, DateOnly startsOn, DateOnly endsOn, string? state)
    {
        var errors = new Dictionary<string, string>();
        var n = (name ?? "").Trim();
        var s = string.IsNullOrWhiteSpace(state) ? Planned : state.Trim().ToLowerInvariant();
        if (n.Length is < 1 or > 120) errors["name"] = "1–120 characters";
        if (endsOn < startsOn) errors["ends_on"] = "Must not be before starts_on";
        if (startsOn == default) errors["starts_on"] = "Required";
        if (s is not (Planned or Active)) errors["state"] = "One of planned, active; close a sprint with CloseTaskSprint";
        return errors.Count == 0 ? (n, s) : throw new ValidationException(errors);
    }

    public static NotFoundException NotFound() => new("TASKS_SPRINT_NOT_FOUND", "No such sprint");

    public static ConflictException AlreadyClosed() => new("TASKS_SPRINT_CLOSED", "The sprint is closed and can no longer change");
}
