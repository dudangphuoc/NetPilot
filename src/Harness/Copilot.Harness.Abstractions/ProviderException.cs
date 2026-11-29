namespace Copilot.Harness;

public sealed class ProviderException(string code, string message, TimeSpan? retryAfter = null) : Exception(message)
{
    public string Code { get; } = code;

    public TimeSpan? RetryAfter { get; } = retryAfter;

    public bool OpensCircuit => Code is ProviderCodes.Unavailable or ProviderCodes.BadResponse;
}
