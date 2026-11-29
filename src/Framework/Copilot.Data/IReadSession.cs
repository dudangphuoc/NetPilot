using Npgsql;

namespace Copilot.Data;

public interface IReadSession
{
    ValueTask<NpgsqlConnection> OpenAsync(CancellationToken ct);
    NpgsqlTransaction? Transaction { get; }
    ValueTask ReleaseAsync(CancellationToken ct);
}
