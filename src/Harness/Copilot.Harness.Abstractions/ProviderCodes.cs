namespace Copilot.Harness;

/// <summary>Provider error codes (20/07 §3).</summary>
public static class ProviderCodes
{
    public const string KeyInvalid = "PROVIDER_KEY_INVALID";
    public const string RateLimited = "RATE_LIMITED";
    public const string StateTooLarge = "PROVIDER_STATE_TOO_LARGE";
    public const string ModelNotFound = "PROVIDER_MODEL_NOT_FOUND";
    public const string Unavailable = "PROVIDER_UNAVAILABLE";
    public const string BadResponse = "PROVIDER_BAD_RESPONSE";
    public const string NoEligibleModel = "PROVIDER_NO_ELIGIBLE_MODEL";
}
