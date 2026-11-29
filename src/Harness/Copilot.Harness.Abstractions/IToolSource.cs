using Microsoft.Extensions.AI;

namespace Copilot.Harness;

public interface IToolSource
{
    ValueTask<IReadOnlyList<AIFunction>> GetAsync(ProviderScope scope, CancellationToken ct);
}
