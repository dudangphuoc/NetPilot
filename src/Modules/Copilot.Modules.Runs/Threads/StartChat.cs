using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Harness;
using Copilot.Modules.Files.Storage;
using Copilot.Modules.Identity.Access;
using Copilot.Modules.Runs.Persistence;
using Copilot.Modules.Runs.Recording;
using Copilot.Security;

namespace Copilot.Modules.Runs.Threads;

/// <summary>One chat turn: new or existing thread, user message (attached files listed) under ParentMessageId
/// (edit: old parent; Guid.Empty: root; default: latest); run starts after commit with the branch as history.</summary>
[Access(AccessKind.Authenticated)]
public sealed record StartChatCommand(Guid? WorkspaceId, string Agent, Guid? ThreadId, Guid? ParentMessageId, string Text, IReadOnlyList<ClientToolSpec> ClientTools,
    IReadOnlyList<Guid>? FileIds = null, string? Model = null, string? Environment = null) : ICommand<ChatStarted>;

/// <summary>Handles <see cref="StartChatCommand"/>.</summary>
public sealed class StartChatCommandHandler(IWriteSession db, IClock clock, ICurrentUser user, WorkspaceAuthorizer auth, ThreadAccess threads,
    Queue.RunQueue queue, FileStore files,
    Copilot.Modules.Knowledge.Ingestion.KnowledgeStore knowledge) : ICommandHandler<StartChatCommand, ChatStarted>
{
    public async ValueTask<ChatStarted> Handle(StartChatCommand c, CancellationToken ct)
    {
        var userId = user.RequireUser();
        if (c.Text.Trim().Length is 0 or > 100_000 || c.Agent.Length is 0 or > 80 || c.Model?.Length > 120)
            throw new ValidationException(new Dictionary<string, string> { ["messages"] = "a user message of 1–100 000 characters and an agent are required" });
        if (c.WorkspaceId is { } ws) await auth.RequireAsync(ws, "workspace.read", ct);
        var threadId = c.ThreadId ?? Ids.New();
        List<MessageRow> messages = [];
        if (c.ThreadId is { } existing)
        {
            var thread = await threads.RequireOwnAsync(existing, ct);
            if (thread.WorkspaceId != c.WorkspaceId) throw new InvalidArgumentException("THREAD_WORKSPACE_MISMATCH", "The thread belongs to another workspace");
            messages = await db.ListMessagesAsync(existing, ct);
        }
        else await db.InsertThreadAsync(threadId, c.WorkspaceId, userId, c.Agent, ThreadTree.Title(c.Text), clock.UtcNow, ct);
        var parent = c.ParentMessageId == Guid.Empty ? null : c.ParentMessageId ?? messages.LastOrDefault()?.Id;
        if (parent is { } p && messages.All(m => m.Id != p)) throw new NotFoundException("THREAD_MESSAGE_NOT_FOUND", "parent_message_id is not in this thread");
        var history = ThreadTree.History(messages, parent, c.ThreadId is { } t ? await db.ListCompactionsAsync(t, ct) : []);
        var text = await WithAttachmentsAsync(c, userId, threadId, ct);
        var userMessage = Ids.New();
        var runId = Guid.CreateVersion7().ToString();
        await db.InsertMessageAsync(userMessage, threadId, parent, "user", text, null, clock.UtcNow, ct);
        await db.InsertThreadRunAsync(runId, threadId, userMessage, clock.UtcNow, ct);
        await db.TouchThreadAsync(threadId, clock.UtcNow, ct);
        history.Add(new Microsoft.Extensions.AI.ChatMessage(Microsoft.Extensions.AI.ChatRole.User, text));
        var request = new RunRequest(c.Agent, threadId.ToString(), history, c.ClientTools, userId.ToString(), c.WorkspaceId?.ToString(), runId, Model(c.Model),
            c.Environment is { Length: > 0 } env ? (RunEnvironment.IsKnown(env) ? env : throw new InvalidArgumentException("ENV_UNKNOWN", "environment is dev or prod")) : null);
        await queue.EnqueueAsync(request, ct);
        return new ChatStarted(runId, threadId, userMessage);
    }

    /// <summary>A picked model, or null for the tier's model.</summary>
    public static string? Model(string? model) => string.IsNullOrWhiteSpace(model) ? null : model.Trim();

    private async Task<string> WithAttachmentsAsync(StartChatCommand c, Guid userId, Guid threadId, CancellationToken ct)
    {
        if (c.FileIds is not { Count: > 0 } ids) return c.Text;
        if (ids.Count > 20) throw new InvalidArgumentException("FILE_TOO_MANY", "At most 20 attachments per message");
        var found = await files.InfosAsync(userId, [.. ids.Distinct()], ct);
        if (found.Count != ids.Distinct().Count()) throw new NotFoundException("FILE_NOT_FOUND", "An attached file does not exist");
        if (c.WorkspaceId is { } ws)
            foreach (var f in found.Where(f => Copilot.Modules.Knowledge.Ingestion.KnowledgeStore.Indexable(f.MediaType)))
                await knowledge.EnqueueAsync(ws, threadId, f, userId, ct);
        var lines = found.Select(f => f.Manifest);
        return c.Text.TrimEnd() + "\n\n" + string.Join("\n", lines);
    }
}
