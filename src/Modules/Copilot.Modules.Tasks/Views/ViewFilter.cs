using Copilot.Cqrs;

namespace Copilot.Modules.Tasks.Views;

public sealed record ViewFilter(string[] Statuses, string[] Assignees, bool Me, string[] Labels, string[] Iterations, bool CurrentIteration, bool? Closed,
    int[] FieldGroups, string[] FieldNames, string[] FieldValues, string[] Terms)
{
    public const int MaxLength = 500;

    public bool AssigneeFilter => Me || Assignees.Length > 0;

    public bool IterationFilter => CurrentIteration || Iterations.Length > 0;

    public static ViewFilter Parse(string? text, IReadOnlyCollection<string> fieldNames)
    {
        var s = text ?? "";
        if (s.Length > MaxLength) throw Invalid(MaxLength + 1, $"at most {MaxLength} characters");
        var lists = new Dictionary<string, List<string>> { ["status"] = [], ["assignee"] = [], ["label"] = [], ["iteration"] = [] };
        var terms = new List<string>();
        var fields = new List<(int Group, string Name, string Value)>();
        bool? closed = null;
        var group = 0;
        foreach (var (pos, key, values) in Tokenize(s))
        {
            var k = key?.ToLowerInvariant();
            if (k is null) terms.AddRange(values.Where(v => v.Length > 0));
            else if (lists.TryGetValue(k, out var list)) list.AddRange(values);
            else if (k == "is") closed = State(pos, values);
            else if (fieldNames.Contains(k, StringComparer.OrdinalIgnoreCase)) fields.AddRange(Field(++group, k, values));
            else throw Invalid(pos, k.Length == 0 ? "missing field name before \":\"" : $"unknown field \"{key}\"");
        }
        return new([.. lists["status"]], [.. lists["assignee"].Where(a => a != "@me")], lists["assignee"].Contains("@me"), [.. lists["label"]],
            [.. lists["iteration"].Where(i => i != "@current")], lists["iteration"].Contains("@current"), closed,
            [.. fields.Select(f => f.Group)], [.. fields.Select(f => f.Name)], [.. fields.Select(f => f.Value)], [.. terms]);
    }

    private static List<(int Group, string Name, string Value)> Field(int group, string name, List<string> values) =>
        [.. values.Select(v => (group, name, v))];

    private static bool? State(int pos, List<string> values)
    {
        if (values.Any(v => v is not ("open" or "closed"))) throw Invalid(pos, "is: takes open or closed");
        return values.Contains("open") && values.Contains("closed") ? null : values.Contains("closed");
    }

    private static List<(int Position, string? Key, List<string> Values)> Tokenize(string s)
    {
        var tokens = new List<(int, string?, List<string>)>();
        var i = 0;
        while (true)
        {
            while (i < s.Length && char.IsWhiteSpace(s[i])) i++;
            if (i >= s.Length) return tokens;
            var start = i;
            var head = Segment(s, ref i, ':');
            if (i < s.Length && s[i] == ':')
            {
                i++;
                tokens.Add((start + 1, head, Values(s, ref i, head)));
            }
            else tokens.Add((start + 1, null, [head.ToLowerInvariant()]));
        }
    }

    private static List<string> Values(string s, ref int i, string key)
    {
        var values = new List<string>();
        while (true)
        {
            var at = i;
            var v = Segment(s, ref i, ',');
            if (v.Length == 0) throw Invalid(at + 1, $"missing value after \"{key}:\"");
            values.Add(v.ToLowerInvariant());
            if (i >= s.Length || s[i] != ',') return values;
            i++;
        }
    }

    private static string Segment(string s, ref int i, char stop)
    {
        if (i < s.Length && s[i] == '"')
        {
            var close = s.IndexOf('"', i + 1);
            if (close < 0) throw Invalid(i + 1, "unclosed quote");
            var quoted = s[(i + 1)..close];
            i = close + 1;
            return quoted;
        }
        var start = i;
        while (i < s.Length && !char.IsWhiteSpace(s[i]) && s[i] != stop && s[i] != '"') i++;
        return s[start..i];
    }

    public static ValidationException Invalid(int position, string message) =>
        new(new Dictionary<string, string> { ["filter"] = $"Position {position}: {message}" });
}
