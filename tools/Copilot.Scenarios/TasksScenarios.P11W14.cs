using Copilot.Cqrs;
using Copilot.Harness.Testing;
using Copilot.Modules.Providers.Connections;
using Copilot.Modules.Providers.Persistence;
using Copilot.Modules.Providers.Runtime;
using Copilot.Modules.Tasks.Access;
using Copilot.Modules.Tasks.Ai;
using Copilot.Modules.Tasks.Bot;
using Copilot.Modules.Tasks.Items;
using Copilot.Modules.Tasks.People;
using Copilot.Modules.Tasks.Persistence;
using Copilot.Modules.Tasks.Projects;
using Npgsql;

namespace Copilot.Scenarios;

public static class TasksP11W14Scenarios
{
    public static IEnumerable<Scenario> All(RunsFixture f)
    {
        yield return new("tasks_p11w14_daily_digest_runs_in_bot_thread", () => Digest(f));
        yield return new("tasks_p11w14_without_provider_posts_notice", () => Missing(f));
        yield return new("tasks_p11w14_jobs_admin_and_schedule", () => Schedule(f));
        yield return new("tasks_p11w14_bot_run_pinned_to_chosen_connection", () => Pinned(f));
    }

    private static async Task<string?> Digest(RunsFixture f)
    {
        var p = await CreateAsync(f, "Dự án BOT");
        var previous = f.Model.Current;
        List<Guid> created = [];
        try
        {
            var connection = await ConnectAsync(f, "sk-proj-bot1");
            created.Add(connection);
            await f.As(f.Frank, m => m.Send(new SetProjectAiCommand(p.Id, connection, "m")).AsTask());
            var item = await f.As(f.Frank, m => m.Send(new CreateTaskItemCommand(p.WorkspaceId, "Việc cho BOT", "", p.Id, null, null, null, null, null, null, null, []))
                .AsTask());
            f.Model.Current = new ScriptedChatClient(
                ScriptedTurn.Call("task_set_field", "b1", new Dictionary<string, object?> { ["id"] = item.Id.ToString(), ["field"] = "Status", ["value"] = "Done" }),
                ScriptedTurn.Say("Tóm tắt ngày: một việc đã xong."));
            var started = await f.As(f.Frank, m => m.Send(new RunProjectBotCommand(p.Id, BotKinds.DailyDigest)).AsTask());
            var queued = (await RunsAsync(f, p)).FirstOrDefault(r => r.Id == started.Id);
            if (queued?.RunId is { } runId) await f.WaitAsync(runId);
            var done = (await RunsAsync(f, p)).FirstOrDefault(r => r.Id == started.Id);
            var bot = (await f.As(f.Frank, m => m.Query(new ListTaskPeopleQuery(p.WorkspaceId)).AsTask())).FirstOrDefault(x => x.DisplayName == BotPerson.Name);
            var events = await f.As(f.Frank, m => m.Query(new ListTaskItemEventsQuery(p.WorkspaceId, item.Id, 50)).AsTask());
            var runRows = done?.RunId is { } id ? await CountAsync(f, "SELECT count(*) FROM runs.runs WHERE id = @id", id) : 0;
            return Expect(started is { Status: "pending", Trigger: "manual" }, $"started {started.Status} {started.Trigger}")
                ?? Expect(done is { Status: "completed", ThreadId: not null } && done.Answer.Contains("một việc đã xong", StringComparison.Ordinal),
                    $"run {done?.Status} answer '{done?.Answer}' error {done?.Error}")
                ?? Expect(runRows == 1, $"runs.runs rows {runRows}")
                ?? Expect(bot is not null && events.Any(e => e.Field == "status" && e.ActorPersonId == bot.Id && e.Source == "copilot"),
                    $"events: {string.Join(",", events.Select(e => $"{e.Field}:{e.Source}:{e.ActorPersonId}"))}; bot {bot?.Id}");
        }
        finally
        {
            f.Model.Current = previous;
            await DeleteAsync(f, p, created);
        }
    }

    private static async Task<string?> Pinned(RunsFixture f)
    {
        var p = await CreateAsync(f, "Dự án BOT hai kết nối");
        var previous = f.Model.Current;
        List<Guid> created = [];
        try
        {
            created.Add(await ConnectAsync(f, "sk-proj-b777"));
            var chosen = await ConnectAsync(f, "sk-proj-a888");
            created.Add(chosen);
            await f.As(f.Frank, m => m.Send(new SetProjectAiCommand(p.Id, chosen, "m")).AsTask());
            f.Model.Current = new ByokChatClient(f.Get<ConnectionResolver>(), f.Get<ChatClientFactory>(), f.Get<CircuitBreaker>(), f.Get<RateGate>(),
                f.Get<UsageRecorder>(), null);
            var started = await f.As(f.Frank, m => m.Send(new RunProjectBotCommand(p.Id, BotKinds.DailyDigest)).AsTask());
            var queued = (await RunsAsync(f, p)).FirstOrDefault(r => r.Id == started.Id);
            if (queued?.RunId is { } runId) await f.WaitAsync(runId);
            var done = (await RunsAsync(f, p)).FirstOrDefault(r => r.Id == started.Id);
            return Expect(done is { Status: "completed" } && done.Answer.Contains("key=a888", StringComparison.Ordinal),
                $"run {done?.Status} answer '{done?.Answer}' error {done?.Error}");
        }
        finally
        {
            f.Model.Current = previous;
            await DeleteAsync(f, p, created);
        }
    }

    private static Task<Guid> ConnectAsync(RunsFixture f, string key) =>
        f.As(f.Gina, m => m.Send(new CreateConnectionCommand(OwnerKind.Instance, null, "Project " + key[^4..] + " " + Guid.CreateVersion7().ToString("N")[^6..],
            ProviderProtocol.Chat, ProviderType.OpenAiCompatible, "https://openai.test/v1", key, "m")).AsTask(), instanceAdmin: true);

    private static async Task<string?> Missing(RunsFixture f)
    {
        var p = await CreateAsync(f, "Dự án BOT chưa cắm");
        try
        {
            var started = await f.As(f.Frank, m => m.Send(new RunProjectBotCommand(p.Id, BotKinds.Triage)).AsTask());
            var run = (await RunsAsync(f, p)).FirstOrDefault(r => r.Id == started.Id);
            return Expect(run is { Status: "missing_provider", RunId: null } && run.Answer.Contains("Chưa cắm provider", StringComparison.Ordinal),
                $"run {run?.Status} {run?.RunId} '{run?.Answer}'");
        }
        finally { await DeleteAsync(f, p); }
    }

    private static async Task<string?> Schedule(RunsFixture f)
    {
        var p = await CreateAsync(f, "Dự án BOT lịch");
        try
        {
            await f.As(f.Frank, m => m.Send(new SetProjectMemberCommand(p.Id, "erin@copilot.local", "write")).AsTask());
            var job = await f.As(f.Frank, m => m.Send(new SaveProjectBotJobCommand(p.Id, "daily_digest", "0 8 * * *", "Asia/Ho_Chi_Minh", true, null)).AsTask());
            var denied = await Throws<ForbiddenException>(() => f.As(f.Erin, m => m.Send(new SaveProjectBotJobCommand(p.Id, "triage", "0 8 * * *", null, true, null)).AsTask()));
            var tooOften = await Throws<ValidationException>(() => f.As(f.Frank, m => m.Send(new SaveProjectBotJobCommand(p.Id, "triage", "* * * * *", null, true, null)).AsTask()));
            await CountAsync(f, "UPDATE tasks.bot_jobs SET next_run_at = now() - interval '1 minute' WHERE id = @id RETURNING 1", job.Id);
            while (await f.Get<BotJobSteps>().RunNextAsync(default)) { }
            var runs = await RunsAsync(f, p);
            var after = (await f.As(f.Frank, m => m.Query(new ListProjectBotJobsQuery(p.Id)).AsTask())).Single();
            return Expect(job is { Kind: "daily_digest", Enabled: true, NextRunAt: not null }, $"job {job.Kind} next {job.NextRunAt}")
                ?? Expect(denied?.Reason == "TASKS_PROJECT_ROLE", $"write member saved a job: {denied?.Reason}")
                ?? Expect(tooOften?.Metadata.ContainsKey("cron") == true, "a cron every minute was accepted")
                ?? Expect(runs.Any(r => r is { Trigger: "schedule", Status: "missing_provider" }), $"runs: {string.Join(",", runs.Select(r => $"{r.Trigger}:{r.Status}"))}")
                ?? Expect(after.NextRunAt > f.Get<Copilot.Security.IClock>().UtcNow, $"next run {after.NextRunAt}");
        }
        finally { await DeleteAsync(f, p); }
    }

    private static Task<List<BotRunView>> RunsAsync(RunsFixture f, ProjectDetailRow p) =>
        f.As(f.Frank, m => m.Query(new ListProjectBotRunsQuery(p.Id)).AsTask());

    private static async Task<ProjectDetailRow> CreateAsync(RunsFixture f, string name)
    {
        var key = "B" + Guid.CreateVersion7().ToString("N")[^8..].ToUpperInvariant();
        return await f.As(f.Frank, m => m.Send(new CreateTaskProjectCommand(key, name, "", "kanban")).AsTask());
    }

    private static async Task DeleteAsync(RunsFixture f, ProjectDetailRow p, List<Guid>? connections = null)
    {
        await f.As(f.Frank, m => m.Send(new DeleteTaskProjectCommand(p.Id)).AsTask());
        foreach (var c in connections ?? []) await f.As(f.Gina, m => m.Send(new DeleteConnectionCommand(c)).AsTask(), instanceAdmin: true);
    }

    private static async Task<long> CountAsync(RunsFixture f, string sql, object id)
    {
        await using var conn = new NpgsqlConnection(f.Connection);
        await conn.OpenAsync();
        await using var cmd = new NpgsqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("id", id);
        return Convert.ToInt64(await cmd.ExecuteScalarAsync() ?? 0L, System.Globalization.CultureInfo.InvariantCulture);
    }

    private static async Task<T?> Throws<T>(Func<Task> body) where T : Exception
    {
        try { await body(); return null; }
        catch (T e) { return e; }
    }

    private static string? Expect(bool condition, string message) => condition ? null : message;
}
