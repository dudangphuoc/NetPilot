using System.Diagnostics;
using Copilot.Cqrs;
using Copilot.Harness;
using Copilot.Modules.Providers.Persistence;
using Copilot.Modules.Providers.Runtime;
using Copilot.Modules.Providers.TypeSafe;
using Microsoft.Extensions.AI;

namespace Copilot.Modules.Providers.Connections;

/// <summary>Check a key with the smallest possible call (20/06 §2): a 16-token chat, or GET /v1/models for
/// TypeSafe.</summary>
[Access(AccessKind.Authenticated)]
public sealed record TestConnectionQuery(Guid ConnectionId) : IQuery<ConnectionTest>;

/// <summary>Handles <see cref="TestConnectionQuery"/>.</summary>
public sealed class TestConnectionQueryHandler(ConnectionAccess access, ConnectionResolver resolver, ChatClientFactory chats, ProviderHttp http)
    : IQueryHandler<TestConnectionQuery, ConnectionTest>
{
    public async ValueTask<ConnectionTest> Handle(TestConnectionQuery q, CancellationToken ct)
    {
        var row = await access.RequireManageAsync(q.ConnectionId, ct);
        var (found, _) = await resolver.ResolveAsync(new ProviderScope(row.WorkspaceId, row.UserId), row.Protocol, row.Id, ct);
        var c = found.Single(x => x.Id == row.Id);
        var started = Stopwatch.GetTimestamp();
        try
        {
            var message = row.Protocol == ProviderProtocol.Decision ? await Decision(c, ct) : await Chat(c, ct);
            return new ConnectionTest(true, "", message, (long)Stopwatch.GetElapsedTime(started).TotalMilliseconds);
        }
        catch (Exception e) when (ProviderErrors.FromException(e, ct) is { } error)
        {
            return new ConnectionTest(false, error.Code, error.Message, (long)Stopwatch.GetElapsedTime(started).TotalMilliseconds);
        }
    }

    private async Task<string> Chat(ResolvedConnection c, CancellationToken ct)
    {
        var response = await chats.Get(c).GetResponseAsync([new ChatMessage(ChatRole.User, "ping")], new ChatOptions { MaxOutputTokens = 16, ModelId = c.Model }, ct);
        return $"{c.Model} answered ({response.Usage?.InputTokenCount ?? 0} input tokens)";
    }

    private async Task<string> Decision(ResolvedConnection c, CancellationToken ct)
    {
        var models = await new TypeSafeDecisionClient(http.Create(TimeSpan.FromSeconds(15)), c.Endpoint, c.ApiKey, c.Model).ListModelsAsync(ct);
        return "models: " + string.Join(", ", models);
    }
}
