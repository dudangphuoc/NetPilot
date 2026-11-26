using Npgsql;

namespace Copilot.Data;

/// <summary>Data sources: read (read-only), write, and graph (write with ag_catalog first on the search_path: Apache
/// AGE operators resolve through it, C-31).</summary>
public sealed class DataSources(NpgsqlDataSource read, NpgsqlDataSource write, NpgsqlDataSource? graph = null)
{
    public NpgsqlDataSource Read { get; } = read;
    public NpgsqlDataSource Write { get; } = write;
    public NpgsqlDataSource Graph { get; } = graph ?? write;

    public static DataSources Create(string connectionString)
    {
        static NpgsqlDataSource Build(string cs) => new NpgsqlSlimDataSourceBuilder(cs).EnableArrays().Build();
        var rw = new NpgsqlConnectionStringBuilder(connectionString);
        if (!connectionString.Contains("Maximum Pool Size", StringComparison.OrdinalIgnoreCase)
            && !connectionString.Contains("MaxPoolSize", StringComparison.OrdinalIgnoreCase))
            rw.MaxPoolSize = 20;
        if (rw.ConnectionIdleLifetime == 300) rw.ConnectionIdleLifetime = 60;
        var ro = new NpgsqlConnectionStringBuilder(rw.ConnectionString) { Options = "-c default_transaction_read_only=on" };
        var graph = new NpgsqlConnectionStringBuilder(rw.ConnectionString) { SearchPath = "ag_catalog,public", MaxPoolSize = 5 };
        return new DataSources(Build(ro.ConnectionString), Build(rw.ConnectionString), Build(graph.ConnectionString));
    }
}
