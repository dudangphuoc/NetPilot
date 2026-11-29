using Copilot.Harness;
using Microsoft.Extensions.AI;

namespace Copilot.Modules.Maf;

public sealed class ScopedFunction(AIFunction inner, ProviderScope scope) : DelegatingAIFunction(inner)
{
    protected override ValueTask<object?> InvokeCoreAsync(AIFunctionArguments arguments, CancellationToken cancellationToken)
    {
        arguments.Context ??= new Dictionary<object, object?>();
        arguments.Context[ProviderScope.Key] = scope;
        return base.InvokeCoreAsync(arguments, cancellationToken);
    }
}
