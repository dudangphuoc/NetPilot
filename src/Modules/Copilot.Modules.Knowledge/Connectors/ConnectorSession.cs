using System.Text;

namespace Copilot.Modules.Knowledge.Connectors;

public sealed record ConnectorSession(
    Guid ConnectorId,
    Guid WorkspaceId,
    IReadOnlyDictionary<string, string> Config,
    string Secret,
    string Cursor,
    IReadOnlyDictionary<string, string> Versions,
    IReadOnlySet<string> Extensions,
    HttpClient Http,
    ConnectorLimits Limits)
{
    private bool PrintMembers(StringBuilder builder)
    {
        builder.Append("ConnectorId = ").Append(ConnectorId).Append(", WorkspaceId = ").Append(WorkspaceId).Append(", Cursor = ").Append(Cursor)
            .Append(", Documents = ").Append(Versions.Count).Append(", Limits = ").Append(Limits);
        return true;
    }
}
