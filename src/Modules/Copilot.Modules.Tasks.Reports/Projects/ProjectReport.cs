using System.Text.Json.Nodes;

namespace Copilot.Modules.Tasks.Reports.Projects;

public sealed record ProjectReport(JsonObject Data, Guid[] ItemIds);
