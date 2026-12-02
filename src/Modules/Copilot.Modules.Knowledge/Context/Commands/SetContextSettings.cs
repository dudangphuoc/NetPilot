using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Identity.Access;
using Copilot.Modules.Knowledge.Persistence;

namespace Copilot.Modules.Knowledge.Context.Commands;

[Access(AccessKind.InstanceAdmin)]
public sealed record SetContextSettingsCommand(ContextSettingsValues Settings) : ICommand<ContextSettingsValues>;

public sealed class SetContextSettingsCommandHandler(IWriteSession db, ContextSettingsCache cache, AfterCommitQueue afterCommit)
    : ICommandHandler<SetContextSettingsCommand, ContextSettingsValues>
{
    public async ValueTask<ContextSettingsValues> Handle(SetContextSettingsCommand c, CancellationToken ct)
    {
        var s = c.Settings;
        var fields = new Dictionary<string, string>();
        void Range(string field, int value, int min, int max)
        {
            if (value < min || value > max) fields[field] = $"Between {min} and {max}";
        }
        Range("shared_tokens", s.SharedTokens, 0, 20_000);
        Range("workspace_tokens", s.WorkspaceTokens, 0, 20_000);
        Range("personal_tokens", s.PersonalTokens, 0, 20_000);
        Range("mcp_tokens", s.McpTokens, 0, 20_000);
        Range("summary_tokens", s.SummaryTokens, 50, 1000);
        Range("stale_days", s.StaleDays, 0, 3650);
        Range("keep_versions", s.KeepVersions, 1, 50);
        if (fields.Count > 0) throw new ValidationException(fields);
        await db.ContextSetSettingsAsync(s.SharedTokens, s.WorkspaceTokens, s.PersonalTokens, s.McpTokens, s.SummaryTokens, s.StaleDays, s.KeepVersions, ct);
        cache.Invalidate();
        afterCommit.Enqueue("knowledge-context-settings", _ => { cache.Invalidate(); return Task.CompletedTask; });
        return s;
    }
}
