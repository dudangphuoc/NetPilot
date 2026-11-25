using Copilot.Data;
using Npgsql;

namespace Copilot.Scenarios;

/// <summary>A throw-away database per run: created, migrated from db/, dropped at the end.</summary>
public sealed class ScratchDatabase : IAsyncDisposable
{
    private readonly string _admin;

    private ScratchDatabase(string admin, string name, string connection)
    {
        _admin = admin;
        Name = name;
        Connection = connection;
    }

    public string Name { get; }

    public string Connection { get; }

    public int Applied { get; private set; }

    public static async Task<ScratchDatabase> CreateAsync(string admin, string dbRoot)
    {
        var name = "copilot_scn_" + Guid.CreateVersion7().ToString("N")[..12];
        await ExecAsync(admin, $"CREATE DATABASE {name}");
        var connection = new NpgsqlConnectionStringBuilder(admin) { Database = name, Pooling = false }.ConnectionString;
        var db = new ScratchDatabase(admin, name, connection);
        await using var source = NpgsqlDataSource.Create(connection);
        db.Applied = await new ScriptRunner(source, TextWriter.Null).ApplyAsync(ScriptRunner.Discover(dbRoot), CancellationToken.None);
        return db;
    }

    public async ValueTask DisposeAsync()
    {
        NpgsqlConnection.ClearAllPools();
        await ExecAsync(_admin, $"DROP DATABASE IF EXISTS {Name} WITH (FORCE)");
    }

    private static async Task ExecAsync(string connection, string sql)
    {
        await using var conn = new NpgsqlConnection(connection);
        await conn.OpenAsync();
        await using var cmd = new NpgsqlCommand(sql, conn);
        await cmd.ExecuteNonQueryAsync();
    }
}
