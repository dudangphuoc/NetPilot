using System.Text;
using Copilot.Modules.Tasks.Extensibility;
using Copilot.Modules.Tasks.Jira.Persistence;
using Copilot.Security;

namespace Copilot.Modules.Tasks.Jira.Client;

public sealed class JiraClientFactory(SecretBox box, JiraOptions options) : IDisposable
{
    public const string UserAgent = "Copilot-Tasks-Jira/1.0";

    private readonly HttpClient http = CreateHttp();

    public JiraOptions Options => options;

    public JiraClient Open(JiraConnectionRow connection) =>
        Create(connection.BaseUrl, connection.AuthEmail, box.Open(connection.Secret, connection.KeyVersion, GlobalIntegrations.OwnerId));

    public JiraClient Create(string baseUrl, string email, string token) =>
        new(http, JiraSite.Normalize(baseUrl, options.AllowAnyHost), "Basic " + Convert.ToBase64String(Encoding.UTF8.GetBytes(email + ":" + token)));

    public void Dispose() => http.Dispose();

    private static HttpClient CreateHttp()
    {
        var handler = new SocketsHttpHandler { UseProxy = false, AllowAutoRedirect = false, PooledConnectionLifetime = TimeSpan.FromMinutes(5) };
        var client = new HttpClient(handler, disposeHandler: true) { Timeout = TimeSpan.FromSeconds(60) };
        client.DefaultRequestHeaders.UserAgent.ParseAdd(UserAgent);
        return client;
    }
}
