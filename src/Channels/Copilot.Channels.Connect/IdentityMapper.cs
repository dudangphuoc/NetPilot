using Copilot.Contracts.V1;
using Copilot.Modules.Identity.Persistence;
using Google.Protobuf.WellKnownTypes;

namespace Copilot.Channels.Connect;

/// <summary>Identity rows to proto messages.</summary>
public static class IdentityMapper
{
    public static ApiKey ToProto(ApiKeyRow k) => new()
    {
        KeyId = k.Id.ToString(), Name = k.Name, Hint = k.Hint, KeyWorkspaceId = k.WorkspaceId?.ToString() ?? "",
        CreatedAt = Timestamp.FromDateTimeOffset(k.CreatedAt), LastUsedAt = Ts(k.LastUsedAt), RevokedAt = Ts(k.RevokedAt),
    };

    public static EmbedKey ToProto(EmbedKeyRow k)
    {
        var key = new EmbedKey
        {
            KeyId = k.Id.ToString(), Agent = k.Agent, Name = k.Name, Hint = k.Hint, RatePerMinute = k.RatePerMinute,
            CreatedAt = Timestamp.FromDateTimeOffset(k.CreatedAt), RevokedAt = Ts(k.RevokedAt),
        };
        key.AllowedOrigins.AddRange(k.AllowedOrigins);
        return key;
    }

    private static Timestamp? Ts(DateTimeOffset? t) => t is { } v ? Timestamp.FromDateTimeOffset(v) : null;
}
