using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Tasks.Extensibility;
using Copilot.Modules.Tasks.Items;
using Copilot.Modules.Tasks.People;
using Copilot.Modules.Tasks.Policies;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace Copilot.Scenarios;

public static class TasksCoreFixScenarios
{
    public static IEnumerable<Scenario> All(RunsFixture f)
    {
        yield return new("tasks_fix_writer_requires_transaction_and_maps_key_race", () => WriterGuards(f));
        yield return new("tasks_fix_patch_validates_only_patched_fields", () => PatchOnly(f));
        yield return new("tasks_fix_created_event_carries_reporter", () => Reporter(f));
        yield return new("tasks_fix_link_person_requires_member", () => Membership(f));
    }

    private static async Task<string?> WriterGuards(RunsFixture f)
    {
        var title = "no-tx-" + Guid.CreateVersion7().ToString("N");
        var noTx = await Throws<InvalidOperationException>(() => f.InScope(f.Gina, sp =>
            sp.GetRequiredService<ItemWriter>().CreateAsync(new TaskItemDraft(f.Workspace, title), TaskSources.Copilot, CancellationToken.None)));
        var written = await ScalarAsync(f, "SELECT count(*) FROM tasks.items WHERE workspace_id = @ws AND title = @v", title);
        var key = "R" + Guid.CreateVersion7().ToString("N")[^6..].ToUpperInvariant() + "-1";
        var race = await RaceAsync(f, key);
        var rows = await ScalarAsync(f, "SELECT count(*) FROM tasks.items WHERE workspace_id = @ws AND key = @v", key);
        return Expect(noTx is not null, "ItemWriter wrote outside a transaction")
            ?? Expect(written == 0, $"rows written without a transaction: {written}")
            ?? Expect(race is ConflictException { Reason: "TASKS_ITEM_KEY_TAKEN" }, $"key race: {race?.GetType().Name} {race?.Message ?? "no error"}")
            ?? Expect(rows == 1, $"rows with the raced key: {rows}");
    }

    private static Task<Exception?> RaceAsync(RunsFixture f, string key) => f.InScope<Exception?>(f.Gina, async a =>
    {
        var db = a.GetRequiredService<IWriteSession>();
        await db.BeginAsync(CancellationToken.None);
        await a.GetRequiredService<ItemWriter>().CreateAsync(new TaskItemDraft(f.Workspace, "race A") { Key = key }, TaskSources.Jira, CancellationToken.None);
        var second = f.InScope<Exception?>(f.Gina, async b =>
        {
            var other = b.GetRequiredService<IWriteSession>();
            await other.BeginAsync(CancellationToken.None);
            try
            {
                await b.GetRequiredService<ItemWriter>().CreateAsync(new TaskItemDraft(f.Workspace, "race B") { Key = key }, TaskSources.Jira, CancellationToken.None);
                await other.CommitAsync(CancellationToken.None);
                return (Exception?)null;
            }
            catch (Exception e)
            {
                await other.RollbackAsync(CancellationToken.None);
                return e;
            }
        });
        await Task.Delay(500);
        await db.CommitAsync(CancellationToken.None);
        return await second;
    });

    private static async Task<string?> PatchOnly(RunsFixture f)
    {
        await f.As(f.Gina, m => m.Send(new SetTaskPolicyCommand(f.Workspace, TaskFeatures.Core, true, "")).AsTask());
        var item = await f.As(f.Frank, m => m.Send(new CreateTaskItemCommand(f.Workspace, "Nhãn cũ", "", null, null, null, null, null, null, null, null, [])).AsTask());
        await ExecAsync(f, "UPDATE tasks.items SET labels = ARRAY(SELECT 'l' || g FROM generate_series(1, 60) g) WHERE id = @id", item.Id);
        var renamed = await f.As(f.Frank, m => m.Send(new UpdateTaskItemCommand(f.Workspace, item.Id, null, new TaskItemFields { Title = "Nhãn cũ đã đổi" })).AsTask());
        var tooMany = await Throws<ValidationException>(() => f.As(f.Frank, m => m.Send(new UpdateTaskItemCommand(f.Workspace, item.Id, null,
            new TaskItemFields { Labels = [.. Enumerable.Range(1, 51).Select(i => $"x{i}")] })).AsTask()));
        var badTitle = await Throws<ValidationException>(() => f.As(f.Frank, m => m.Send(new UpdateTaskItemCommand(f.Workspace, item.Id, null,
            new TaskItemFields { Title = "  " })).AsTask()));
        return Expect(renamed is { Title: "Nhãn cũ đã đổi", Version: 2 } && renamed.Labels.Length == 60, $"title patch on legacy labels: {renamed.Title} labels={renamed.Labels.Length}")
            ?? Expect(tooMany?.Metadata.ContainsKey("labels") == true && tooMany.Metadata.Count == 1, $"labels patch: {string.Join(",", tooMany?.Metadata.Keys ?? [])}")
            ?? Expect(badTitle?.Metadata.Keys.SequenceEqual(["title"]) == true, $"title patch: {string.Join(",", badTitle?.Metadata.Keys ?? [])}");
    }

    private static async Task<string?> Reporter(RunsFixture f)
    {
        await f.As(f.Gina, m => m.Send(new SetTaskPolicyCommand(f.Workspace, TaskFeatures.Core, true, "")).AsTask());
        var person = await f.As(f.Gina, m => m.Send(new LinkTaskPersonCommand(f.Workspace, null, "Rita Reporter", null, null, null, null)).AsTask());
        var itemId = await f.InScope(f.Gina, async sp =>
        {
            var db = sp.GetRequiredService<IWriteSession>();
            await db.BeginAsync(CancellationToken.None);
            var change = await sp.GetRequiredService<ItemWriter>().CreateAsync(new TaskItemDraft(f.Workspace, "Có người báo") { ReporterPersonId = person },
                TaskSources.Copilot, CancellationToken.None);
            await db.CommitAsync(CancellationToken.None);
            return change.ItemId;
        });
        var events = await f.As(f.Frank, m => m.Query(new ListTaskItemEventsQuery(f.Workspace, itemId, 50)).AsTask());
        var reporter = events.SingleOrDefault(e => e.Field == "reporter_person_id");
        return Expect(reporter is { Old: null } && reporter.New?.Contains(person.ToString(), StringComparison.Ordinal) == true,
            $"created events: {string.Join(",", events.Select(e => $"{e.Field}={e.New}"))}");
    }

    private static async Task<string?> Membership(RunsFixture f)
    {
        await f.As(f.Gina, m => m.Send(new SetTaskPolicyCommand(f.Workspace, TaskFeatures.Core, true, "")).AsTask());
        var outsider = Guid.CreateVersion7();
        await ExecAsync(f, "INSERT INTO iam.users (id, email, name, is_instance_admin, created_at) VALUES (@id, 'out-' || @id::text || '@copilot.local', 'Otto', false, now())", outsider);
        var refused = await Throws<ValidationException>(() => f.As(f.Gina, m => m.Send(new LinkTaskPersonCommand(f.Workspace, null, "Otto", null, outsider, null, null)).AsTask()));
        var stored = await ScalarAsync(f, "SELECT count(*) FROM tasks.people WHERE workspace_id = @ws AND display_name = @v", "Otto");
        var legacy = Guid.CreateVersion7();
        await using (var conn = new NpgsqlConnection(f.Connection))
        {
            await conn.OpenAsync();
            await using var cmd = new NpgsqlCommand("INSERT INTO tasks.people (id, workspace_id, user_id, display_name, created_at, updated_at) VALUES (@p, @ws, @u, 'Otto cũ', now(), now())", conn);
            cmd.Parameters.AddWithValue("p", legacy);
            cmd.Parameters.AddWithValue("ws", f.Workspace);
            cmd.Parameters.AddWithValue("u", outsider);
            await cmd.ExecuteNonQueryAsync();
        }
        var kept = await f.As(f.Gina, m => m.Send(new LinkTaskPersonCommand(f.Workspace, legacy, "Otto đã nghỉ", null, outsider, null, null)).AsTask());
        return Expect(refused?.Metadata.ContainsKey("user_id") == true, $"outsider link: {refused?.Message ?? "accepted"}")
            ?? Expect(stored == 0, $"outsider rows: {stored}")
            ?? Expect(kept == legacy, "editing a person whose user already left was refused");
    }

    private static async Task ExecAsync(RunsFixture f, string sql, Guid id)
    {
        await using var conn = new NpgsqlConnection(f.Connection);
        await conn.OpenAsync();
        await using var cmd = new NpgsqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("id", id);
        await cmd.ExecuteNonQueryAsync();
    }

    private static async Task<long> ScalarAsync(RunsFixture f, string sql, string value)
    {
        await using var conn = new NpgsqlConnection(f.Connection);
        await conn.OpenAsync();
        await using var cmd = new NpgsqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("ws", f.Workspace);
        cmd.Parameters.AddWithValue("v", value);
        return (long)(await cmd.ExecuteScalarAsync() ?? 0L);
    }

    private static async Task<T?> Throws<T>(Func<Task> body) where T : Exception
    {
        try { await body(); return null; }
        catch (T e) { return e; }
    }

    private static string? Expect(bool condition, string message) => condition ? null : message;
}
