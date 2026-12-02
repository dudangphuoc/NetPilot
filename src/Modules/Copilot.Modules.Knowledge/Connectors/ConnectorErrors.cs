using Copilot.Cqrs;

namespace Copilot.Modules.Knowledge.Connectors;

public static class ConnectorErrors
{
    public const string Source = "KNOWLEDGE_CONNECTOR_SOURCE: cannot reach or read the source";

    public static InvalidOperationException Interrupted(string why) => new("KNOWLEDGE_CONNECTOR_INTERRUPTED: " + why);

    public static string Describe(Exception e)
    {
        if (ConnectorHttp.HostError(e) is { } host) return $"{host.Reason}: {host.Message}";
        return e switch
        {
            ValidationException v => "VALIDATION_FAILED: " + string.Join(", ", v.Metadata.Select(m => $"{m.Key} {m.Value}")),
            AppException app => app.Message.StartsWith(app.Reason, StringComparison.Ordinal) ? app.Message : $"{app.Reason}: {app.Message}",
            InvalidOperationException op when op.Message.StartsWith("KNOWLEDGE_", StringComparison.Ordinal) => op.Message,
            InvalidOperationException op => "KNOWLEDGE_CONNECTOR_SOURCE: " + op.Message,
            _ => Source,
        };
    }
}
