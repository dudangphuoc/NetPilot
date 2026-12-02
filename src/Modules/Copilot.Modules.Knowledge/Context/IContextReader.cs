namespace Copilot.Modules.Knowledge.Context;

public interface IContextReader
{
    Task<IReadOnlyList<ContextEntry>> ListAsync(ContextScope scope, string? layer, string? kind, string? after, int limit, CancellationToken ct);
    Task<ContextDocument?> GetAsync(ContextScope scope, string uri, CancellationToken ct);
    Task<IReadOnlyList<ContextHit>> SearchAsync(ContextScope scope, string query, int limit, CancellationToken ct);
    Task<IReadOnlyList<ContextPrompt>> PromptsAsync(ContextScope scope, CancellationToken ct);
}
