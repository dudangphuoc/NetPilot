using Copilot.Cqrs;
using Copilot.Security;

namespace Copilot.Modules.Knowledge.Connectors;

public sealed class ConnectorDrafts(IEnumerable<IConnectorSource> sources, ConnectorHostGuard guard, ConnectorOptions options, IClock clock)
{
    private static readonly string[] Kinds = [ConnectorKinds.S3, ConnectorKinds.Git, ConnectorKinds.Web, ConnectorKinds.Push];

    public IConnectorSource? Provider(string kind) => sources.FirstOrDefault(s => s.Kind == kind);

    public async Task ValidateAsync(string kind, string scope, string name, Dictionary<string, string> config, string secret, bool hasSecret, string cron,
        string timezone, int maxDocuments, CancellationToken ct)
    {
        if (!Kinds.Contains(kind)) throw new InvalidArgumentException("VALIDATION_FAILED", "kind: s3 | git | web | push");
        if (scope is not (ConnectorScopes.Workspace or ConnectorScopes.Private or ConnectorScopes.Instance))
            throw new InvalidArgumentException("VALIDATION_FAILED", "scope: workspace | private | instance");
        if (name.Trim().Length is 0 or > 200) throw new InvalidArgumentException("VALIDATION_FAILED", "name: 1–200 characters");
        if (maxDocuments < 0) throw new InvalidArgumentException("VALIDATION_FAILED", "max_documents: 0 (server default) or more");
        if (kind == ConnectorKinds.Push)
        {
            if (config.Count > 0 || secret.Length > 0 || cron.Trim().Length > 0)
                throw new InvalidArgumentException("VALIDATION_FAILED", "push connectors take no config, secret or cron");
            ConnectorSchedule.Validate("", timezone, clock.UtcNow, options.MinIntervalMinutes);
            return;
        }
        var provider = Provider(kind) ?? throw new PreconditionException("KNOWLEDGE_CONNECTOR_KIND", $"{kind} connectors are not available on this node");
        ConnectorConfig.Extensions(config);
        provider.Validate(config, hasSecret);
        ConnectorSchedule.Validate(cron, timezone, clock.UtcNow, options.MinIntervalMinutes);
        if (scope != ConnectorScopes.Instance) await CheckHostsAsync(provider, config, ct);
    }

    public void RequireSameHosts(string kind, IReadOnlyDictionary<string, string> before, IReadOnlyDictionary<string, string> after)
    {
        if (Provider(kind) is not { } provider) return;
        static string Origins(IEnumerable<Uri> uris) => string.Join(' ', uris.Select(u => u.GetLeftPart(UriPartial.Authority).ToLowerInvariant()).Order(StringComparer.Ordinal));
        if (Origins(provider.Endpoints(before)) != Origins(provider.Endpoints(after)))
            throw new InvalidArgumentException("VALIDATION_FAILED", "secret: enter the secret again when the connector points at another host");
    }

    public async Task CheckHostsAsync(IConnectorSource provider, IReadOnlyDictionary<string, string> config, CancellationToken ct)
    {
        if (guard.Guard.AllowPrivate) return;
        foreach (var endpoint in provider.Endpoints(config)) await guard.Guard.AddressesAsync(endpoint.Host.Trim('[', ']'), ct);
    }
}
