using System.Globalization;
using System.Text.RegularExpressions;
using Copilot.Cqrs;
using Npgsql;

namespace Copilot.Modules.Knowledge.Stores;

public static partial class PgVectorConnection
{
    public static string Schema(string collection)
    {
        var schema = collection.Trim().Length == 0 ? StoreKinds.DefaultCollection : collection.Trim();
        return SchemaName().IsMatch(schema) ? schema
            : throw new InvalidArgumentException("VALIDATION_FAILED", "schema: lowercase letters, digits and _, starting with a letter or _ (max 63)");
    }

    public static NpgsqlConnectionStringBuilder Parse(string connectionString)
    {
        try
        {
            var builder = new NpgsqlConnectionStringBuilder(connectionString);
            if (string.IsNullOrWhiteSpace(builder.Host)) throw new ArgumentException("Host is missing");
            return builder;
        }
        catch (ArgumentException e)
        {
            throw new InvalidArgumentException("VALIDATION_FAILED", "connection string: " + e.GetType().Name + ", expected Host=…;Database=…;Username=…;Password=…");
        }
    }

    public static string Endpoint(string connectionString)
    {
        var builder = Parse(connectionString);
        return builder.Host + ":" + builder.Port.ToString(CultureInfo.InvariantCulture) + "/" + builder.Database;
    }

    public static IReadOnlyList<PgHost> HostEntries(string connectionString) =>
        [.. Parse(connectionString).Host!.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).Select(Split)];

    public static string WithHosts(string connectionString, string hosts) => new NpgsqlConnectionStringBuilder(connectionString) { Host = hosts }.ConnectionString;

    public static string Hint(string connectionString)
    {
        var builder = Parse(connectionString);
        return (builder.Username ?? "") + "@" + builder.Host;
    }

    public static string ForStore(string connectionString, string schema)
    {
        var builder = Parse(connectionString);
        builder.SearchPath = schema + ",public";
        builder.Options = ((builder.Options ?? "") + " -c hnsw.iterative_scan=relaxed_order -c hnsw.ef_search=100").Trim();
        builder.ApplicationName ??= "copilot-knowledge";
        if (!connectionString.Contains("Maximum Pool Size", StringComparison.OrdinalIgnoreCase)
            && !connectionString.Contains("MaxPoolSize", StringComparison.OrdinalIgnoreCase))
            builder.MaxPoolSize = 10;
        return builder.ConnectionString;
    }

    private static PgHost Split(string entry)
    {
        if (entry.StartsWith('['))
        {
            var end = entry.IndexOf(']', StringComparison.Ordinal);
            if (end < 0) return new PgHost(entry, null);
            return new PgHost(entry[1..end], end + 1 < entry.Length && entry[end + 1] == ':' ? entry[(end + 2)..] : null);
        }
        var colon = entry.IndexOf(':', StringComparison.Ordinal);
        return colon >= 0 && entry.Count(c => c == ':') == 1 ? new PgHost(entry[..colon], entry[(colon + 1)..]) : new PgHost(entry, null);
    }

    [GeneratedRegex("^[a-z_][a-z0-9_]{0,62}$")]
    private static partial Regex SchemaName();
}
