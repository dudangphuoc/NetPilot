using System.Runtime.CompilerServices;
using Copilot.Harness;
using Copilot.Modules.Providers.Persistence;
using Microsoft.Extensions.AI;

namespace Copilot.Modules.Providers.Runtime;

/// <summary>The harness's IChatClient: per call resolves the caller's allowed keys, skips open circuits / RPM, falls
/// back on outage or rate limit (never after a bad key), maps errors, records usage (40-module/providers).</summary>
public sealed class ByokChatClient(ConnectionResolver resolver, ChatClientFactory factory, CircuitBreaker circuit, RateGate rate, UsageRecorder usage,
    IChatClient? fallbackDefault) : IChatClient
{
    public async Task<ChatResponse> GetResponseAsync(IEnumerable<ChatMessage> messages, ChatOptions? options = null, CancellationToken cancellationToken = default) =>
        await GetStreamingResponseAsync(messages, options, cancellationToken).ToChatResponseAsync(cancellationToken);

    public async IAsyncEnumerable<ChatResponseUpdate> GetStreamingResponseAsync(IEnumerable<ChatMessage> messages, ChatOptions? options = null,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        var scope = ProviderScope.From(options);
        var (candidates, instanceAllowed) = await resolver.ResolveAsync(scope, ProviderProtocol.Chat, null, cancellationToken);
        if (candidates.Count == 0)
        {
            if (fallbackDefault is null || !instanceAllowed) throw new ProviderException(ProviderCodes.NoEligibleModel, "No provider key is available for this user/workspace");
            await foreach (var u in fallbackDefault.GetStreamingResponseAsync(messages, options, cancellationToken)) yield return u;
            yield break;
        }
        var history = messages as IList<ChatMessage> ?? [.. messages];
        ProviderException? last = null;
        foreach (var c in candidates)
        {
            if (circuit.IsOpen(c.Id)) { last = new(ProviderCodes.Unavailable, "Provider circuit is open"); continue; }
            if (!rate.TryAcquire(c.Id, c.RpmLimit)) { last = new(ProviderCodes.RateLimited, "Requests-per-minute limit of this key reached"); continue; }
            var attempt = new Attempt(factory.Get(c), c);
            await foreach (var u in attempt.RunAsync(history, options, cancellationToken)) yield return u;
            await usage.RecordAsync(c.Id, attempt.Input, attempt.Output, attempt.Error is not null);
            if (attempt.Error is null) { circuit.Success(c.Id); yield break; }
            if (attempt.Error.OpensCircuit) circuit.Failure(c.Id);
            if (attempt.Emitted || attempt.Error.Code is not (ProviderCodes.Unavailable or ProviderCodes.RateLimited or ProviderCodes.BadResponse)) throw attempt.Error;
            last = attempt.Error;
        }
        throw last ?? new ProviderException(ProviderCodes.NoEligibleModel, "No provider key is available");
    }

    public object? GetService(Type serviceType, object? serviceKey = null) => serviceType.IsInstanceOfType(this) ? this : null;

    public void Dispose() { }

    /// <summary>One try on one connection: streams updates, remembers usage, catches the error so the caller can
    /// decide to fall back (only while nothing has been emitted).</summary>
    private sealed class Attempt(IChatClient client, ResolvedConnection connection)
    {
        public long Input { get; private set; }
        public long Output { get; private set; }
        public bool Emitted { get; private set; }
        public ProviderException? Error { get; private set; }

        public async IAsyncEnumerable<ChatResponseUpdate> RunAsync(IList<ChatMessage> messages, ChatOptions? options, [EnumeratorCancellation] CancellationToken ct)
        {
            var o = options?.Clone() ?? new ChatOptions();
            o.ModelId ??= connection.Model;
            using var activity = HarnessTelemetry.Start("provider.attempt", ProviderScope.From(options).RunId ?? "", System.Diagnostics.ActivityKind.Client);
            activity?.SetTag("gen_ai.system", connection.Type.ToString());
            activity?.SetTag("gen_ai.request.model", o.ModelId);
            activity?.SetTag("copilot.connection_id", connection.Id);
            await using var e = client.GetStreamingResponseAsync(messages, o, ct).GetAsyncEnumerator(ct);
            while (true)
            {
                ChatResponseUpdate? update = null;
                try
                {
                    if (await e.MoveNextAsync()) update = e.Current;
                }
                catch (Exception ex) when (ProviderErrors.FromException(ex, ct) is { } mapped)
                {
                    Error = mapped;
                }
                if (update is null)
                {
                    if (Error is not null) HarnessTelemetry.Fail(activity, Error.Code, Error.Message);
                    yield break;
                }
                foreach (var usage in update.Contents.OfType<UsageContent>())
                {
                    if (connection.CostMicros(usage.Details.InputTokenCount ?? 0, usage.Details.OutputTokenCount ?? 0) is { } cost)
                        (usage.Details.AdditionalCounts ??= [])[UsageCounts.CostMicros] = cost;
                    Input += usage.Details.InputTokenCount ?? 0;
                    Output += usage.Details.OutputTokenCount ?? 0;
                }
                Emitted = true;
                yield return update;
            }
        }
    }
}
