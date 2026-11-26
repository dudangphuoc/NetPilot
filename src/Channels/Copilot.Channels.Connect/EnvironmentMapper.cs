using Copilot.Modules.Agents.Environments;
using Google.Protobuf.WellKnownTypes;
using V1 = Copilot.Contracts.V1;

namespace Copilot.Channels.Connect;

/// <summary>Environment settings and views ↔ proto (S-06, C-33).</summary>
public static class EnvironmentMapper
{
    public static V1.EnvironmentSettings ToProto(EnvironmentSettings s)
    {
        var p = new V1.EnvironmentSettings();
        p.Agents.Add(s.Agents ?? []);
        p.Templates.Add(s.Templates ?? []);
        p.TierModels.Add(s.TierModels ?? []);
        p.Flags.Add(s.Flags ?? []);
        if (s.PolicyVersion is { } pv) p.PolicyVersion = pv;
        if (s.MaxSteps is { } ms) p.MaxSteps = ms;
        if (s.ToolTimeoutSeconds is { } tt) p.ToolTimeoutSeconds = tt;
        if (s.DailyTokenBudget is { } b) p.DailyTokenBudget = b;
        return p;
    }

    public static EnvironmentSettings FromProto(V1.EnvironmentSettings? p) => p is null ? new() : new(
        p.Agents.Count > 0 ? new(p.Agents) : null, p.Templates.Count > 0 ? new(p.Templates) : null, p.HasPolicyVersion ? p.PolicyVersion : null,
        p.HasMaxSteps ? p.MaxSteps : null, p.HasToolTimeoutSeconds ? p.ToolTimeoutSeconds : null, p.HasDailyTokenBudget ? p.DailyTokenBudget : null,
        p.TierModels.Count > 0 ? new(p.TierModels) : null, p.Flags.Count > 0 ? new(p.Flags) : null);

    public static V1.GetEnvironmentsResponse ToProto(EnvironmentsView v)
    {
        var r = new V1.GetEnvironmentsResponse();
        if (v.LatestPolicy is { } lp) r.LatestPolicyVersion = lp;
        r.Environments.AddRange(v.Environments.Select(e => new V1.EnvironmentState
        {
            Name = e.Name, Settings = ToProto(e.Settings), Effective = ToProto(e.Effective), UpdatedBy = e.UpdatedBy?.ToString() ?? "",
            UpdatedAt = e.UpdatedAt is { } u ? Timestamp.FromDateTimeOffset(u) : null, PromotedAt = e.PromotedAt is { } p ? Timestamp.FromDateTimeOffset(p) : null,
        }));
        r.Agents.AddRange(v.Agents.Where(a => a.PublishedVersion is not null).Select(a => new V1.PinnableAgent { Key = a.Key, Name = a.Name, PublishedVersion = a.PublishedVersion!.Value }));
        r.Templates.AddRange(v.Templates.Select(t => { var p = new V1.PinnableTemplate { Key = t.Key }; p.Versions.AddRange(t.Versions); return p; }));
        return r;
    }
}
