using System.Text.Json.Nodes;

namespace Copilot.Modules.Tasks.Reports.Import;

public sealed record LayoutExtract(JsonArray Blocks, List<LayoutExtractFile> Files);
