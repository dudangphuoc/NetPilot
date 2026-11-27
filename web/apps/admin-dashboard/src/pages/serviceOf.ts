/** Which service is behind a tool (flow diagrams): plugins → sandbox / vision / knowledge, `x__y` → MCP, the rest host. */
export function serviceOf(tool: string): { key: string; label: string } {
  if (/^(file_|report_|chart_)/.test(tool)) return { key: "sandbox", label: "Sandbox" };
  if (tool.startsWith("vision_")) return { key: "vision", label: "Vision (qwen2.5vl)" };
  if (tool.startsWith("knowledge_")) return { key: "knowledge", label: "Knowledge (pgvector + AGE)" };
  if (tool === "tool_search" || tool === "tool_load") return { key: "catalog", label: "Catalog / plugin" };
  if (tool.includes("__")) return { key: "mcp", label: "MCP" };
  return { key: "host", label: "Host tool" };
}
