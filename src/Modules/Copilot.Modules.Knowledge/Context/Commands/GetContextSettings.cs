using Copilot.Cqrs;

namespace Copilot.Modules.Knowledge.Context.Commands;

[Access(AccessKind.Authenticated)]
public sealed record GetContextSettingsQuery : IQuery<ContextSettingsValues>;

public sealed class GetContextSettingsQueryHandler(ContextSettingsCache settings) : IQueryHandler<GetContextSettingsQuery, ContextSettingsValues>
{
    public ValueTask<ContextSettingsValues> Handle(GetContextSettingsQuery q, CancellationToken ct) => settings.GetAsync(ct);
}
