namespace Copilot.Harness;

/// <summary>Keys the provider layer adds to UsageDetails.AdditionalCounts (C-34).</summary>
public static class UsageCounts
{
    /// <summary>Cost of the call in micro-USD (tokens × the model's price per million tokens).</summary>
    public const string CostMicros = "copilot.cost_micros";
}
