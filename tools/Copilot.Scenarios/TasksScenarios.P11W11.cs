using Copilot.Cqrs;
using Copilot.Modules.Providers.Connections;
using Copilot.Modules.Providers.Persistence;
using Copilot.Modules.Providers.Runtime;
using Copilot.Modules.Tasks.Access;
using Copilot.Modules.Tasks.Ai;
using Copilot.Modules.Tasks.Persistence;
using Copilot.Modules.Tasks.Projects;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.DependencyInjection;

namespace Copilot.Scenarios;

public static class TasksP11W11Scenarios
{
    private const string OpenAi = "https://openai.test/v1";

    public static IEnumerable<Scenario> All(RunsFixture f)
    {
        yield return new("tasks_p11w11_admin_picks_connection_and_chats", () => Chat(f));
        yield return new("tasks_p11w11_write_cannot_change", () => WriteDenied(f));
        yield return new("tasks_p11w11_connection_of_other_project_rejected", () => OtherProject(f));
        yield return new("tasks_p11w11_bot_without_provider_missing", () => Missing(f));
        yield return new("tasks_p11w11_chat_pinned_to_chosen_connection", () => Pinned(f));
    }

    private static async Task<string?> Chat(RunsFixture f)
    {
        var p = await CreateAsync(f, f.Frank, "Dự án AI");
        var previous = f.Model.Current;
        try
        {
            var connection = await ConnectAsync(f, p, "sk-proj-a111");
            var ai = await f.As(f.Frank, m => m.Send(new SetProjectAiCommand(p.Id, connection, "m")).AsTask());
            var read = await f.As(f.Frank, m => m.Query(new GetProjectAiQuery(p.Id)).AsTask());
            f.Model.Current = new ByokChatClient(f.Get<ConnectionResolver>(), f.Get<ChatClientFactory>(), f.Get<CircuitBreaker>(), f.Get<RateGate>(),
                f.Get<UsageRecorder>(), null);
            var answer = await f.InScope(f.Frank, async sp =>
                (await (await sp.GetRequiredService<ProjectChatClients>().ForProjectAsync(p.WorkspaceId, p.Id, null, default))
                    .GetResponseAsync([new ChatMessage(ChatRole.User, "xin chào")])).Text);
            return Expect(ai.BotConnectionId == connection && ai.BotModel == "m", $"saved {ai.BotConnectionId} {ai.BotModel}")
                ?? Expect(read == ai, "get differs from set")
                ?? Expect(answer == "key=a111", $"answer {answer}");
        }
        finally
        {
            f.Model.Current = previous;
            await DeleteAsync(f, f.Frank, p);
        }
    }

    private static async Task<string?> Pinned(RunsFixture f)
    {
        var p = await CreateAsync(f, f.Frank, "Dự án hai kết nối");
        var previous = f.Model.Current;
        try
        {
            await ConnectAsync(f, p, "sk-proj-b444");
            var chosen = await ConnectAsync(f, p, "sk-proj-a555");
            await f.As(f.Frank, m => m.Send(new SetProjectAiCommand(p.Id, chosen, "m")).AsTask());
            f.Model.Current = new ByokChatClient(f.Get<ConnectionResolver>(), f.Get<ChatClientFactory>(), f.Get<CircuitBreaker>(), f.Get<RateGate>(),
                f.Get<UsageRecorder>(), null);
            var answer = await f.InScope(f.Frank, async sp =>
                (await (await sp.GetRequiredService<ProjectChatClients>().ForProjectAsync(p.WorkspaceId, p.Id, null, default))
                    .GetResponseAsync([new ChatMessage(ChatRole.User, "xin chào")])).Text);
            return Expect(answer == "key=a555", $"answer {answer}");
        }
        finally
        {
            f.Model.Current = previous;
            await DeleteAsync(f, f.Frank, p);
        }
    }

    private static async Task<string?> WriteDenied(RunsFixture f)
    {
        var p = await CreateAsync(f, f.Frank, "Dự án AI ghi");
        try
        {
            var connection = await ConnectAsync(f, p, "sk-proj-b222");
            await f.As(f.Frank, m => m.Send(new SetProjectMemberCommand(p.Id, "erin@copilot.local", "write")).AsTask());
            var denied = await Throws<ForbiddenException>(() => f.As(f.Erin, m => m.Send(new SetProjectAiCommand(p.Id, connection, "m")).AsTask()));
            var badModel = await Throws<InvalidArgumentException>(() => f.As(f.Frank, m => m.Send(new SetProjectAiCommand(p.Id, connection, "other")).AsTask()));
            var after = await f.As(f.Frank, m => m.Query(new GetProjectAiQuery(p.Id)).AsTask());
            return Expect(denied is not null, "write member changed the provider")
                ?? Expect(badModel?.Reason == "TASKS_PROJECT_AI_MODEL", $"unknown model accepted: {badModel?.Reason}")
                ?? Expect(after.BotConnectionId is null, "provider changed");
        }
        finally { await DeleteAsync(f, f.Frank, p); }
    }

    private static async Task<string?> OtherProject(RunsFixture f)
    {
        var a = await CreateAsync(f, f.Frank, "Dự án A");
        var b = await CreateAsync(f, f.Frank, "Dự án B");
        try
        {
            var connection = await WorkspaceConnectAsync(f, f.Frank, a, "sk-proj-c333");
            var rejected = await Throws<InvalidArgumentException>(() => f.As(f.Frank, m => m.Send(new SetProjectAiCommand(b.Id, connection, "m")).AsTask()));
            return Expect(rejected?.Reason == "TASKS_PROJECT_AI_CONNECTION", $"connection of A picked in B: {rejected?.Reason}");
        }
        finally
        {
            await DeleteAsync(f, f.Frank, a);
            await DeleteAsync(f, f.Frank, b);
        }
    }

    private static async Task<string?> Missing(RunsFixture f)
    {
        var p = await CreateAsync(f, f.Frank, "Dự án chưa cắm");
        try
        {
            var missing = await Throws<PreconditionException>(() => f.InScope(f.Frank, sp =>
                sp.GetRequiredService<ProjectChatClients>().ForProjectAsync(p.WorkspaceId, p.Id, null, default)));
            return Expect(missing?.Reason == "TASKS_PROJECT_AI_MISSING", $"bot got a client: {missing?.Reason}");
        }
        finally { await DeleteAsync(f, f.Frank, p); }
    }

    private static async Task<ProjectDetailRow> CreateAsync(RunsFixture f, Guid owner, string name)
    {
        var key = "A" + Guid.CreateVersion7().ToString("N")[^8..].ToUpperInvariant();
        return await f.As(owner, m => m.Send(new CreateTaskProjectCommand(key, name, "")).AsTask());
    }

    private static async Task<Guid> ConnectAsync(RunsFixture f, ProjectDetailRow p, string key)
    {
        var id = await f.As(f.Gina, m => m.Send(new CreateConnectionCommand(OwnerKind.Instance, null, "Project " + key[^4..] + " " + p.Key, ProviderProtocol.Chat,
            ProviderType.OpenAiCompatible, OpenAi, key, "m")).AsTask(), instanceAdmin: true);
        Created.Add((p.Id, id));
        return id;
    }

    private static Task<Guid> WorkspaceConnectAsync(RunsFixture f, Guid who, ProjectDetailRow p, string key) =>
        f.As(who, m => m.Send(new CreateConnectionCommand(OwnerKind.Workspace, p.WorkspaceId, "Project " + key[^4..], ProviderProtocol.Chat,
            ProviderType.OpenAiCompatible, OpenAi, key, "m")).AsTask());

    private static readonly List<(Guid Project, Guid Connection)> Created = [];

    private static async Task DeleteAsync(RunsFixture f, Guid owner, ProjectDetailRow p)
    {
        await f.As(owner, m => m.Send(new DeleteTaskProjectCommand(p.Id)).AsTask());
        foreach (var c in Created.Where(c => c.Project == p.Id).Select(c => c.Connection).ToList())
            await f.As(f.Gina, m => m.Send(new DeleteConnectionCommand(c)).AsTask(), instanceAdmin: true);
        Created.RemoveAll(c => c.Project == p.Id);
    }

    private static async Task<T?> Throws<T>(Func<Task> body) where T : Exception
    {
        try { await body(); return null; }
        catch (T e) { return e; }
    }

    private static string? Expect(bool condition, string message) => condition ? null : message;
}
