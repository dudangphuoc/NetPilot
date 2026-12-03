using System.Globalization;
using Copilot.Cqrs;
using Copilot.Modules.Tasks.Persistence;
using V1 = Copilot.Contracts.V1;

namespace Copilot.Channels.Connect;

public static class TaskInsightProto
{
    public static V1.BurnupPoint From(InsightBurnupRow r) => new() { Day = Day(r.Day), Scope = r.Scope, Done = r.Done };

    public static V1.IterationProgress From(InsightIterationRow r) => new()
    {
        Id = r.Id.ToString(), Name = r.Name, StartsOn = Day(r.StartsOn), EndsOn = Day(r.EndsOn), State = r.State, Total = r.Total, Todo = r.Todo,
        InProgress = r.InProgress, Done = r.Done,
    };

    public static V1.BreakdownRow From(InsightBreakdownRow r) => new()
    {
        Key = r.Key, Label = r.Label, Total = r.Total, Todo = r.Todo, InProgress = r.InProgress, Done = r.Done,
    };

    public static DateOnly? OptionalDay(string value, string field)
    {
        if (value.Length == 0) return null;
        return DateOnly.TryParseExact(value, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var day)
            ? day
            : throw new InvalidArgumentException("VALIDATION_FAILED", $"{field} must be YYYY-MM-DD", new Dictionary<string, string> { [field] = "YYYY-MM-DD" });
    }

    public static Guid? OptionalId(string value, string field) => value.Length == 0 ? null : ProtoIds.Parse(value, field);

    private static string Day(DateOnly day) => day.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
}
