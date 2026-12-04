using System.Globalization;
using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Identity.Access;
using Copilot.Modules.Tasks.Extensibility;
using Copilot.Modules.Tasks.Portfolio;
using Copilot.Security;

namespace Copilot.Modules.Tasks.Quality.Portfolio;

public sealed class PortfolioPerformanceReader(IReadSession db, ICurrentUser user, IClock clock, ITaskPrSource prs)
{
    public const string Person = "person";
    public const string Team = "team";
    public const string Week = "week";
    public const string Sprint = "sprint";
    public const int MaxDays = 26 * 7;

    public async Task<PortfolioPerformance> ReadAsync(PortfolioPerformanceFilter f, CancellationToken ct)
    {
        var group = Pick(f.Group, "group", Person, Team);
        var period = Pick(f.Period, "period", Week, Sprint);
        var to = f.To ?? DateOnly.FromDateTime(clock.UtcNow.UtcDateTime).AddDays(1);
        var from = f.From ?? to.AddDays(-28);
        if (from >= to || to.DayNumber - from.DayNumber > MaxDays)
            throw new ValidationException(new Dictionary<string, string> { ["to"] = $"After from and at most {MaxDays} days later" });
        var projects = await new PortfolioScope(db, user).ProjectsAsync(f.ProjectIds, ct);
        if (projects.Count == 0) return new([], [], from, to, null);
        var (userId, ids, start, end) = (user.RequireUser(), projects.Select(p => p.ProjectId).ToArray(), Utc(from), Utc(to));
        var buckets = await DoneAsync(group, period, userId, ids, start, end, ct);
        if (period == Week) await AddPrReworkAsync(buckets, group, projects, userId, ids, start, end, ct);
        var rows = buckets.Select(kv => new PortfolioPerformanceRow(kv.Key.Item1, kv.Value.Name, kv.Key.Item2, kv.Value.Start, kv.Value.Throughput,
                Math.Round(Median(kv.Value.CycleHours), 2), kv.Value.OnTimeSample == 0 ? 0 : Math.Round((double)kv.Value.OnTime / kv.Value.OnTimeSample, 4),
                kv.Value.OnTimeSample, kv.Value.Rework))
            .OrderBy(r => r.GroupName, StringComparer.OrdinalIgnoreCase).ThenBy(r => r.GroupKey, StringComparer.Ordinal)
            .ThenBy(r => r.PeriodStart, StringComparer.Ordinal).ThenBy(r => r.PeriodKey, StringComparer.Ordinal).ToList();
        var blockers = await BlockersAsync(group, userId, ids, ct);
        return new(rows, blockers, from, to, projects[0].WorkspaceId);
    }

    private async Task<Dictionary<(string, string), PortfolioBucket>> DoneAsync(string group, string period, Guid userId, Guid[] ids, DateTimeOffset start,
        DateTimeOffset end, CancellationToken ct)
    {
        var buckets = new Dictionary<(string, string), PortfolioBucket>();
        foreach (var row in await db.PortfolioDoneFactsAsync(userId, ids, start, end, ct))
        {
            if (GroupOf(group, row.ProjectId, row.ProjectKey, row.ProjectName, row.AssigneeUserId, row.PersonId, row.AssigneeName) is not { } g) continue;
            var (key, startsOn) = period == Week ? WeekOf(row.DoneAt) : (row.SprintName ?? "", row.SprintStartsOn is { } s ? Date(s) : "");
            var b = Get(buckets, g, key, startsOn);
            b.Throughput++;
            b.Rework += row.Reopens;
            if (row.StartedAt is { } started) b.CycleHours.Add((row.DoneAt - started).TotalHours);
            if (row.Commitment is not { } commitment) continue;
            b.OnTimeSample++;
            if (DateOnly.FromDateTime(row.DoneAt.UtcDateTime) <= commitment) b.OnTime++;
        }
        return buckets;
    }

    private async Task<List<PortfolioBlockers>> BlockersAsync(string group, Guid userId, Guid[] ids, CancellationToken ct)
    {
        var now = clock.UtcNow;
        return [.. (await db.PortfolioBlockerFactsAsync(userId, ids, ct))
            .Select(r => (Group: GroupOf(group, r.ProjectId, r.ProjectKey, r.ProjectName, r.AssigneeUserId, r.PersonId, r.AssigneeName), Days: (now - r.Since).TotalDays))
            .Where(x => x.Group is not null)
            .GroupBy(x => x.Group!.Value.Key)
            .Select(g => new PortfolioBlockers(g.Key, g.First().Group!.Value.Name, g.Count(), Math.Round(Median([.. g.Select(x => x.Days)]), 2)))
            .OrderBy(b => b.GroupName, StringComparer.OrdinalIgnoreCase)];
    }

    private async Task AddPrReworkAsync(Dictionary<(string, string), PortfolioBucket> buckets, string group, List<PortfolioProjectRow> projects, Guid userId, Guid[] ids,
        DateTimeOffset start, DateTimeOffset end, CancellationToken ct)
    {
        var people = (await db.PortfolioGitHubPeopleAsync(userId, ids, ct)).ToLookup(p => p.ProjectId);
        foreach (var project in projects)
        {
            var logins = people[project.ProjectId].GroupBy(p => p.GithubLogin, StringComparer.OrdinalIgnoreCase)
                .ToDictionary(g => g.Key, g => g.First(), StringComparer.OrdinalIgnoreCase);
            if (logins.Count == 0 && group == Person) continue;
            foreach (var pr in await prs.ListMergedAsync(project.WorkspaceId, start, end, ct))
            {
                if (pr.ChangesRequestedRounds == 0 || pr.MergedAt is not { } merged) continue;
                var author = logins.GetValueOrDefault(pr.AuthorLogin);
                if (GroupOf(group, project.ProjectId, project.Key, project.Name, author?.UserId, author?.PersonId, author?.DisplayName) is not { } g) continue;
                var (key, startsOn) = WeekOf(merged);
                Get(buckets, g, key, startsOn).Rework += pr.ChangesRequestedRounds;
            }
        }
    }

    private static (string Key, string Name)? GroupOf(string group, Guid projectId, string projectKey, string projectName, Guid? userId, Guid? personId,
        string? name)
    {
        if (group == Team) return (projectId.ToString(), $"{projectKey} · {projectName}");
        if ((userId ?? personId) is not { } id) return null;
        return (id.ToString(), name ?? "");
    }

    private static PortfolioBucket Get(Dictionary<(string, string), PortfolioBucket> buckets, (string Key, string Name) group, string period, string start)
    {
        if (!buckets.TryGetValue((group.Key, period), out var b)) buckets[(group.Key, period)] = b = new PortfolioBucket(group.Name, start);
        return b;
    }

    private static (string Key, string Start) WeekOf(DateTimeOffset at)
    {
        var day = at.UtcDateTime.Date;
        var monday = day.AddDays(-(((int)day.DayOfWeek + 6) % 7));
        return ($"{ISOWeek.GetYear(day)}-W{ISOWeek.GetWeekOfYear(day):00}", Date(DateOnly.FromDateTime(monday)));
    }

    private static string Pick(string? value, string field, string first, string second)
    {
        var v = (value ?? "").Trim().ToLowerInvariant();
        if (v.Length == 0) return first;
        return v == first || v == second ? v : throw new ValidationException(new Dictionary<string, string> { [field] = $"{first} or {second}" });
    }

    private static DateTimeOffset Utc(DateOnly date) => new(date.ToDateTime(TimeOnly.MinValue), TimeSpan.Zero);

    public static string Date(DateOnly date) => date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

    private static double Median(List<double> values)
    {
        if (values.Count == 0) return 0;
        values.Sort();
        var mid = values.Count / 2;
        return values.Count % 2 == 1 ? values[mid] : (values[mid - 1] + values[mid]) / 2;
    }
}
