using Copilot.Harness;
using Microsoft.Extensions.AI;

namespace Copilot.Modules.Maf;

/// <summary>A Copilot tool invoked for a MAF agent with the run's ProviderScope in its context.</summary>
public sealed class ScopedFunction(AIFunction inner, ProviderScope scope) : DelegatingAIFunction(inner)
{
    protected override ValueTask<object?> InvokeCoreAsync(AIFunctionArguments arguments, CancellationToken cancellationToken)
    {
        arguments.Context ??= new Dictionary<object, object?>();
        arguments.Context[ProviderScope.Key] = scope;
        return base.InvokeCoreAsync(arguments, cancellationToken);
    }
}
