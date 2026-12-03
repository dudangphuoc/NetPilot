using Copilot.Cqrs;

namespace Copilot.Modules.Tasks.Jira.Client;

public static class JiraSite
{
    private const string CloudSuffix = ".atlassian.net";

    public static string Normalize(string baseUrl, bool allowAnyHost)
    {
        if (!Uri.TryCreate(baseUrl.Trim(), UriKind.Absolute, out var uri) || uri.UserInfo.Length > 0 || uri.Query.Length > 0 || uri.Fragment.Length > 0
            || uri.AbsolutePath.Trim('/').Length > 0)
            throw Invalid("base_url must look like https://<site>.atlassian.net");
        if (allowAnyHost ? uri.Scheme is not ("https" or "http") : uri.Scheme != "https")
            throw Invalid("base_url must use https");
        if (!allowAnyHost && (!uri.Host.EndsWith(CloudSuffix, StringComparison.OrdinalIgnoreCase) || uri.Host.Length <= CloudSuffix.Length || !uri.IsDefaultPort))
            throw Invalid("Only Jira Cloud sites (https://<site>.atlassian.net) are supported");
        return uri.GetLeftPart(UriPartial.Authority).ToLowerInvariant();
    }

    private static InvalidArgumentException Invalid(string message) => new("TASKS_JIRA_SITE", message);
}
