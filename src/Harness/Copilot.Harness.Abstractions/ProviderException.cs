namespace Copilot.Harness;

/// <summary>A provider call failed with a Copilot provider code (ProviderCodes, 20/07 §3).</summary>
public sealed class ProviderException(string code, string message, TimeSpan? retryAfter = null) : Exception(message)
{
    public string Code { get; } = code;

    public TimeSpan? RetryAfter { get; } = retryAfter;

    /// <summary>Only server-side failures count towards the circuit breaker (04 §11.4).</summary>
    public bool OpensCircuit => Code is ProviderCodes.Unavailable or ProviderCodes.BadResponse;
}
