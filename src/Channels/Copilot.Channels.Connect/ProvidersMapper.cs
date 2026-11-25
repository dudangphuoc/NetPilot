using Copilot.Cqrs;
using Copilot.Harness;
using Copilot.Modules.Providers.Persistence;
using Google.Protobuf.WellKnownTypes;
using V1 = Copilot.Contracts.V1;

namespace Copilot.Channels.Connect;

/// <summary>Proto ↔ Providers types. Unspecified enums are INVALID_ARGUMENT.</summary>
public static class ProvidersMapper
{
    public static V1.Connection ToProto(ConnectionRow r) => new()
    {
        Id = r.Id.ToString(), Owner = (V1.ConnectionOwner)((int)r.OwnerKind + 1), WorkspaceId = r.WorkspaceId?.ToString() ?? "", UserId = r.UserId?.ToString() ?? "",
        Name = r.Name, Protocol = (V1.ProviderProtocol)((int)r.Protocol + 1), Type = (V1.ProviderType)((int)r.ProviderType + 1), Endpoint = r.Endpoint,
        KeyHint = r.KeyHint, DefaultModel = r.DefaultModel, CreatedAt = Timestamp.FromDateTimeOffset(r.CreatedAt), RotatedAt = Timestamp.FromDateTimeOffset(r.RotatedAt),
    };

    public static OwnerKind Owner(V1.ConnectionOwner o) => o == V1.ConnectionOwner.Unspecified ? throw Missing("owner") : (OwnerKind)((int)o - 1);

    public static ProviderProtocol Protocol(V1.ProviderProtocol p) => p == V1.ProviderProtocol.Unspecified ? throw Missing("protocol") : (ProviderProtocol)((int)p - 1);

    public static ProviderType Type(V1.ProviderType t) => t == V1.ProviderType.Unspecified ? throw Missing("type") : (ProviderType)((int)t - 1);

    public static DecisionRequest ToRequest(V1.DecideRequest r) => new(r.State,
        [.. r.Questions.Select(q => new DecisionQuestion(q.Id, Kind(q.Kind), q.Instructions, [.. q.Options.Select(o => new DecisionOption(o.Key, o.Description.Length > 0 ? o.Description : null))]))],
        r.DeadlineMs > 0 ? TimeSpan.FromMilliseconds(r.DeadlineMs) : null);

    public static V1.DecideResponse ToProto(DecisionResult result)
    {
        var response = new V1.DecideResponse { DecidedBy = result.DecidedBy, InputTokens = result.Usage?.InputTokenCount ?? 0 };
        foreach (var (id, a) in result.Answers)
        {
            var answer = new V1.DecisionAnswer { QuestionId = id, Kind = (V1.DecisionKind)((int)a.Kind + 1), Choice = a.Choice ?? "" };
            if (a.Score is { } s) answer.Score = s;
            if (a.Value is { } v) answer.Value = v;
            if (a.Confidence is { } c) answer.Confidence = c;
            if (a.Probabilities is not null) foreach (var (k, p) in a.Probabilities) answer.Probabilities[k] = p;
            response.Answers.Add(answer);
        }
        return response;
    }

    public static V1.UsageMinute ToProto(UsageRow u) => new()
    {
        Minute = Timestamp.FromDateTimeOffset(u.Minute), Requests = u.Requests, Errors = u.Errors, InputTokens = u.InputTokens, OutputTokens = u.OutputTokens,
    };

    private static Harness.DecisionKind Kind(V1.DecisionKind k) => k == V1.DecisionKind.Unspecified ? throw Missing("kind") : (Harness.DecisionKind)((int)k - 1);

    private static InvalidArgumentException Missing(string field) =>
        new("VALIDATION_FAILED", $"{field} is required", new Dictionary<string, string> { [field] = "Required" });
}
