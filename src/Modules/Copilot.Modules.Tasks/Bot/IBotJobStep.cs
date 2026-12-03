using Copilot.Cqrs;

namespace Copilot.Modules.Tasks.Bot;

public interface IBotJobStep
{
    string Kind { get; }

    Task<string> RunAsync(IMediator mediator, BotStepInput input, CancellationToken ct);
}
