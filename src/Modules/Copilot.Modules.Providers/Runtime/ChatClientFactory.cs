using System.ClientModel;
using System.ClientModel.Primitives;
using System.Collections.Concurrent;
using Copilot.Harness;
using Copilot.Modules.Providers.Anthropic;
using Copilot.Modules.Providers.Connectors;
using Copilot.Modules.Providers.Persistence;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.DependencyInjection;
using OpenAI;

namespace Copilot.Modules.Providers.Runtime;

/// <summary>Builds and caches one IChatClient per (connection, rotated_at, model): rotating or deleting a key
/// changes rotated_at, so the next call builds a fresh client with the new key (20/06 §2).</summary>
public sealed class ChatClientFactory(ProviderHttp http, IServiceProvider services)
{
    private readonly ConcurrentDictionary<(Guid, DateTimeOffset, string), IChatClient> _cache = new();
    private readonly HttpClient _client = http.Create(TimeSpan.FromMinutes(5));

    public IChatClient Get(ResolvedConnection c) => _cache.GetOrAdd((c.Id, c.RotatedAt, c.Model), _ => Create(c));

    private IChatClient Create(ResolvedConnection c) => c.Type switch
    {
        ProviderType.Anthropic => new AnthropicChatClient(_client, c.Endpoint, c.ApiKey, c.Model),
        ProviderType.OpenAiCompatible => OpenAi(c.Endpoint, c.ApiKey, c.Model),
        ProviderType.DeepSeek => new DeepSeek.DeepSeekChatClient(_client, c.Endpoint, c.ApiKey, c.Model),
        ProviderType.GithubCopilot => new CopilotConnectorChatClient(
            services.GetService<IConnectorClient>() ?? throw new ProviderException(ProviderCodes.Unavailable, "The GitHub Copilot connector is not configured on this server"),
            services.GetRequiredService<GitHubTokenSource>(), c.Id, c.ApiKey, c.Model),
        _ => throw new InvalidOperationException($"{c.Type} is not a chat provider"),
    };

    public IChatClient OpenAi(string endpoint, string apiKey, string model) => new ThinkTagChatClient(
        new OpenAIClient(new ApiKeyCredential(apiKey), new OpenAIClientOptions { Endpoint = new Uri(endpoint), Transport = new HttpClientPipelineTransport(_client), RetryPolicy = new ClientRetryPolicy(0) })
            .GetChatClient(model)
            .AsIChatClient(), ThinkTagChatClient.OpensImplicitly(model));
}
