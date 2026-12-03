using System.Text.Json;
using System.Text.Json.Nodes;
using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Identity.Access;
using Copilot.Modules.Tasks.Access;
using Copilot.Modules.Tasks.Persistence;
using Copilot.Security;

namespace Copilot.Modules.Tasks.Bot;

[Access(AccessKind.Authenticated)]
public sealed record SaveProjectBotJobCommand(Guid ProjectId, string Kind, string Cron, string? Timezone, bool Enabled, string? SettingsJson) : ICommand<BotJobRow>;

public sealed class SaveProjectBotJobCommandHandler(IWriteSession db, ICurrentUser user, IClock clock, ProjectAccess access, BotPerson bot)
    : ICommandHandler<SaveProjectBotJobCommand, BotJobRow>
{
    public async ValueTask<BotJobRow> Handle(SaveProjectBotJobCommand c, CancellationToken ct)
    {
        var kind = BotKinds.Require(c.Kind);
        var p = await access.RequireAsync(c.ProjectId, ProjectRole.Admin, ct);
        var (cron, zone, now) = (c.Cron.Trim(), string.IsNullOrWhiteSpace(c.Timezone) ? "UTC" : c.Timezone.Trim(), clock.UtcNow);
        BotSchedule.Validate(cron, zone, now);
        var settings = Settings(c.SettingsJson);
        await bot.EnsureMemberAsync(p.WorkspaceId, p.Id, ct);
        await db.BotJobUpsertAsync(Ids.New(), p.WorkspaceId, p.Id, kind, cron, zone, c.Enabled, settings,
            c.Enabled ? BotSchedule.Next(cron, zone, now) : null, user.RequireUser(), now, ct);
        return (await db.BotJobListAsync(p.WorkspaceId, p.Id, ct)).First(j => j.Kind == kind);
    }

    private static string Settings(string? json)
    {
        if (string.IsNullOrWhiteSpace(json)) return "{}";
        if (json.Length > 4_000) throw Invalid("At most 4 000 characters");
        try { return JsonNode.Parse(json) is JsonObject o ? o.ToJsonString() : throw Invalid("A JSON object"); }
        catch (JsonException) { throw Invalid("A JSON object"); }
    }

    private static ValidationException Invalid(string message) => new(new Dictionary<string, string> { ["settings_json"] = message });
}
