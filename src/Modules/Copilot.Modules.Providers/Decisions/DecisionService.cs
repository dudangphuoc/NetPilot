using Copilot.Harness;
using Copilot.Modules.Providers.Persistence;
using Copilot.Modules.Providers.Runtime;
using Copilot.Modules.Providers.TypeSafe;

namespace Copilot.Modules.Providers.Decisions;

/// <summary>Decision with BYOK key, state-size check before sending, hard deadline (default 1.5 s) and the caller's
/// heuristic when the model is unavailable, slow or unsure (C-22). DecidedBy says which one answered.</summary>
public sealed class DecisionService(ConnectionResolver resolver, ProviderHttp http, CircuitBreaker circuit, RateGate rate, UsageRecorder usage, DecisionSettings settings)
    : IDecisionService
{
    public static readonly TimeSpan DefaultDeadline = TimeSpan.FromMilliseconds(1500);
    public const int DefaultMaxStateTokens = 32_000;
    private readonly HttpClient _client = http.Create(TimeSpan.FromSeconds(30));

    public async ValueTask<DecisionResult> DecideAsync(ProviderScope scope, DecisionRequest request, Func<DecisionResult>? heuristic, CancellationToken ct)
    {
        DecisionRules.Validate(request);
        var (connections, _) = await resolver.ResolveAsync(scope, ProviderProtocol.Decision, null, ct);
        var connection = connections.FirstOrDefault(c => !circuit.IsOpen(c.Id));
        if (connection is null) return Fallback(heuristic, connections.Count == 0 ? "no_connection" : "circuit_open", ProviderCodes.NoEligibleModel);
        CheckStateSize(request, connection);
        if (!rate.TryAcquire(connection.Id, connection.RpmLimit)) return Fallback(heuristic, "rate_limited", ProviderCodes.RateLimited);
        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(ct);
        deadline.CancelAfter(request.Deadline ?? DefaultDeadline);
        try
        {
            var result = await new TypeSafeDecisionClient(_client, connection.Endpoint, connection.ApiKey, connection.Model).DecideAsync(request, deadline.Token);
            circuit.Success(connection.Id);
            await usage.RecordAsync(connection.Id, result.Usage?.InputTokenCount ?? 0, result.Usage?.OutputTokenCount ?? 0, false);
            return request.MinConfidence is { } min && result.MinConfidence < min && heuristic is not null ? heuristic() with { Fallback = "low_confidence" } : result;
        }
        catch (OperationCanceledException) when (!ct.IsCancellationRequested)
        {
            circuit.Failure(connection.Id);
            await usage.RecordAsync(connection.Id, 0, 0, true);
            return Fallback(heuristic, "deadline", ProviderCodes.Unavailable);
        }
        catch (Exception e) when (ProviderErrors.FromException(e, ct) is { } error)
        {
            if (error.OpensCircuit) circuit.Failure(connection.Id);
            await usage.RecordAsync(connection.Id, 0, 0, true);
            if (error.Code is ProviderCodes.StateTooLarge or ProviderErrors.BadRequest) throw error;
            return heuristic is null ? throw error : heuristic() with { Fallback = error.Code };
        }
    }

    private void CheckStateSize(DecisionRequest request, ResolvedConnection connection)
    {
        var limit = connection.MaxStateTokens ?? DefaultMaxStateTokens;
        var longest = request.Questions.Max(q => q.Instructions.Length + q.Options.Sum(o => o.Key.Length + (o.Description?.Length ?? 0)));
        var estimate = (int)Math.Ceiling((request.State.Length + longest) / settings.CharsPerToken);
        if (estimate > limit)
            throw new ProviderException(ProviderCodes.StateTooLarge, $"State ≈ {estimate} tokens exceeds the model limit {limit}; shorten it (not truncated automatically)");
    }

    private static DecisionResult Fallback(Func<DecisionResult>? heuristic, string why, string code) =>
        heuristic is null ? throw new ProviderException(code, $"Decision model not used: {why}") : heuristic() with { Fallback = why };
}
