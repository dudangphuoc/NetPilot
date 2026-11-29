using Npgsql;

namespace Copilot.Data;

public interface IWriteSession : IReadSession
{
    ValueTask BeginAsync(CancellationToken ct);
    ValueTask CommitAsync(CancellationToken ct);
    ValueTask RollbackAsync(CancellationToken ct);
    bool InTransaction { get; }
}
