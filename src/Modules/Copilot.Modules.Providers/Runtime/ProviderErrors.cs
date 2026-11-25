using System.Net;
using Copilot.Harness;

namespace Copilot.Modules.Providers.Runtime;

/// <summary>The one place mapping provider HTTP failures to Copilot codes (04 §11.4, TypeSafe docs).</summary>
public static class ProviderErrors
{
    public const string BadRequest = "PROVIDER_BAD_REQUEST";

    public static ProviderException FromStatus(int status, string body, TimeSpan? retryAfter = null)
    {
        var detail = Excerpt(body);
        return status switch
        {
            401 or 403 => new(ProviderCodes.KeyInvalid, $"The provider rejected the API key ({status})"),
            429 => new(ProviderCodes.RateLimited, $"Provider rate limit reached{(retryAfter is { } r ? $", retry after {r.TotalSeconds:0.#} s" : "")}", retryAfter),
            413 => new(ProviderCodes.StateTooLarge, "Request body too large for the provider"),
            400 when body.Contains("max_tokens_exceeded", StringComparison.Ordinal) || body.Contains("context_length", StringComparison.Ordinal) =>
                new(ProviderCodes.StateTooLarge, "Input is longer than the model's context"),
            404 => new(ProviderCodes.ModelNotFound, $"Model or endpoint not found: {detail}"),
            400 or 422 => new(BadRequest, $"The provider rejected the request ({status}): {detail}"),
            >= 500 => new(ProviderCodes.Unavailable, $"Provider error {status}"),
            _ => new(ProviderCodes.Unavailable, $"Unexpected provider status {status}"),
        };
    }

    public static async Task<ProviderException> FromResponseAsync(HttpResponseMessage response, CancellationToken ct) =>
        FromStatus((int)response.StatusCode, await response.Content.ReadAsStringAsync(ct), RetryAfter(response));

    /// <summary>Network failures and timeouts that are not the caller's cancellation.</summary>
    public static ProviderException? FromException(Exception e, CancellationToken ct) => e switch
    {
        ProviderException p => p,
        System.ClientModel.ClientResultException c when c.Status > 0 => FromStatus(c.Status, c.GetRawResponse()?.Content.ToString() ?? c.Message),
        System.ClientModel.ClientResultException => new(ProviderCodes.Unavailable, "Provider unreachable"),
        HttpRequestException => new(ProviderCodes.Unavailable, "Provider unreachable"),
        TaskCanceledException or OperationCanceledException when !ct.IsCancellationRequested => new(ProviderCodes.Unavailable, "Provider timed out"),
        System.Text.Json.JsonException => new(ProviderCodes.BadResponse, "Provider returned malformed JSON"),
        _ => null,
    };

    private static TimeSpan? RetryAfter(HttpResponseMessage response) =>
        response.Headers.RetryAfter?.Delta;

    private static string Excerpt(string body) => body.Length <= 200 ? body : body[..200] + "…";

    public static bool IsSuccess(HttpStatusCode code) => (int)code is >= 200 and < 300;
}
