using Copilot.Modules.Tasks.Bot;
using Copilot.Modules.Tasks.Persistence;
using Google.Protobuf.WellKnownTypes;
using V1 = Copilot.Contracts.V1;

namespace Copilot.Channels.Connect;

public static class TaskBotProto
{
    public static V1.ProjectBotJob From(BotJobRow j) => new()
    {
        Id = j.Id.ToString(), ProjectId = j.ProjectId.ToString(), Kind = j.Kind, Cron = j.Cron, Timezone = j.Timezone, Enabled = j.Enabled,
        SettingsJson = j.Settings, NextRunAt = j.NextRunAt is { } next ? Timestamp.FromDateTimeOffset(next) : null, LastRunId = j.LastRunId ?? "",
        UpdatedAt = Timestamp.FromDateTimeOffset(j.UpdatedAt),
    };

    public static V1.ProjectBotRun From(BotRunView r) => new()
    {
        Id = r.Id.ToString(), Kind = r.Kind, Trigger = r.Trigger, Status = r.Status, RunId = r.RunId ?? "", Answer = r.Answer, Error = r.Error ?? "",
        ThreadId = r.ThreadId?.ToString() ?? "", CreatedAt = Timestamp.FromDateTimeOffset(r.CreatedAt),
    };

    public static V1.ProjectBotRun From(BotRunRow r) => From(new BotRunView(r.Id, r.Kind, r.Trigger, r.Status, r.RunId, "", r.Error, null, r.CreatedAt));
}
