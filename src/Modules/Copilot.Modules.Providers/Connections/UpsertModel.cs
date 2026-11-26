using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Providers.Persistence;

namespace Copilot.Modules.Providers.Connections;

/// <summary>Declare a model of a connection: tier, state limit for decision models, requests per minute, availability,
/// prices in USD per million input / output tokens (C-34).</summary>
[Access(AccessKind.Authenticated)]
public sealed record UpsertModelCommand(Guid ConnectionId, string Model, string Tier, int? MaxStateTokens, int? RpmLimit, bool Available,
    decimal? InputPrice = null, decimal? OutputPrice = null) : ICommand<bool>;

/// <summary>Handles <see cref="UpsertModelCommand"/>.</summary>
public sealed class UpsertModelCommandHandler(IWriteSession db, ConnectionAccess access) : ICommandHandler<UpsertModelCommand, bool>
{
    public async ValueTask<bool> Handle(UpsertModelCommand c, CancellationToken ct)
    {
        ProviderRules.RequireModel(c.Model, c.Tier, c.MaxStateTokens, c.RpmLimit);
        if (c.InputPrice is < 0 or > 10_000 || c.OutputPrice is < 0 or > 10_000)
            throw new ValidationException(new Dictionary<string, string> { ["price"] = "USD per million tokens, 0–10000" });
        await access.RequireManageAsync(c.ConnectionId, ct);
        await db.UpsertModelAsync(c.ConnectionId, c.Model.Trim(), c.Tier, c.MaxStateTokens, c.RpmLimit, c.Available, c.InputPrice, c.OutputPrice, ct);
        return true;
    }
}
