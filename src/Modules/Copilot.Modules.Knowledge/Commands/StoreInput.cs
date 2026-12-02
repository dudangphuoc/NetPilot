using System.Text.RegularExpressions;
using Copilot.Cqrs;
using Copilot.Modules.Knowledge.Stores;

namespace Copilot.Modules.Knowledge.Commands;

public static partial class StoreInput
{
    public static string Name(string name)
    {
        var trimmed = name.Trim();
        return trimmed.Length is > 0 and <= 100 ? trimmed : throw new InvalidArgumentException("VALIDATION_FAILED", "name: 1–100 characters");
    }

    public static StoreConfig Resolve(string kind, string endpoint, string collection, string secret)
    {
        switch (kind)
        {
            case StoreKinds.PgVector:
                if (secret.Length == 0) throw new InvalidArgumentException("VALIDATION_FAILED", "secret: the Postgres connection string is required");
                return new StoreConfig(PgVectorConnection.Endpoint(secret), PgVectorConnection.Schema(collection), secret);
            case StoreKinds.Qdrant:
                var url = endpoint.Trim();
                if (!Uri.TryCreate(url, UriKind.Absolute, out var uri) || uri.Scheme is not ("http" or "https") || uri.UserInfo.Length > 0)
                    throw new InvalidArgumentException("VALIDATION_FAILED", "endpoint: an http(s) gRPC URL such as https://qdrant.example.com:6334");
                var name = collection.Trim().Length == 0 ? StoreKinds.DefaultCollection : collection.Trim();
                if (!CollectionName().IsMatch(name)) throw new InvalidArgumentException("VALIDATION_FAILED", "collection: letters, digits, _ and - (max 64)");
                return new StoreConfig(url, name, secret);
            default:
                throw new InvalidArgumentException("KNOWLEDGE_STORE_KIND", "kind: pgvector | qdrant");
        }
    }

    public static string Hint(string kind, string secret) =>
        secret.Length == 0 ? "" : kind == StoreKinds.PgVector ? PgVectorConnection.Hint(secret) : secret.Length >= 12 ? "…" + secret[^4..] : "";

    [GeneratedRegex("^[A-Za-z0-9_-]{1,64}$")]
    private static partial Regex CollectionName();
}
