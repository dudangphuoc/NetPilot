import { useState } from "react";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { api, errorMessage, errorReason, type ToolInfo } from "@copilot/client";
import { Badge, Card, ErrorBox, Field, Json, PageHeader, Sheet, Skeleton, t as tr } from "@copilot/ui";
import { useWorkspaceId } from "@copilot/ui";

/** S-09: tool catalog, MCP servers, try a tool. */
export function Tools() {
  const ws = useWorkspaceId();
  const tools = useQuery({ queryKey: ["tools", ws], queryFn: () => api.tools.listTools({ workspaceId: ws }) });
  const [trying, setTrying] = useState<ToolInfo | null>(null);
  return (
    <>
      <PageHeader title="Tools & MCP">{tr("Tool không khai read-only bị coi là có side effect → mặc định chờ duyệt.")}</PageHeader>
      <ErrorBox error={tools.error ? errorMessage(tools.error) : null} />
      <Card title={tr("Plugin của chuyên gia")} className="mb-4">
        <p className="mb-2 text-xs text-fg-muted">{tr("Chuyên gia `auto` tự nạp plugin khi tin nhắn khớp từ khoá, hoặc gọi tool_search / tool_load giữa chừng.")}</p>
        <div className="grid gap-2 md:grid-cols-2">
          {(tools.data?.plugins ?? []).map((p) => (
            <div key={p.key} className="rounded-md border border-line p-2 text-sm">
              <div className="flex items-center gap-2"><span className="font-medium">{p.name}</span><Badge tone="violet">{p.key}</Badge></div>
              <div className="text-xs text-fg-muted">{p.description}</div>
              <div className="mt-1 flex flex-wrap gap-1">
                {(tools.data?.tools ?? []).filter((x) => p.tools.some((pat) => pat.endsWith("*") ? x.name.startsWith(pat.slice(0, -1)) : x.name === pat)).map((x) => <Badge key={x.name}>{x.name}</Badge>)}
              </div>
              <div className="mt-1 text-[11px] text-fg-subtle">{tr("Từ khoá:")} {p.keywords.join(", ")}</div>
            </div>
          ))}
        </div>
      </Card>
      <McpServers />
      <Card fill title="Catalog">
        {tools.isLoading ? <Skeleton /> : (
          <table className="w-full text-sm">
            <tbody>{tools.data?.tools.map((t) => (
              <tr key={t.name} className="border-t border-line">
                <td className="py-1.5 mono">{t.name}</td>
                <td className="text-fg-muted">{t.description}</td>
                <td>{t.sideEffect ? <Badge tone="amber">side effect</Badge> : <Badge tone="emerald">read-only</Badge>}</td>
                <td><Badge tone={t.source === "builtin" ? "slate" : "sky"}>{t.source}</Badge></td>
                <td className="text-right"><button className="btn-ghost px-2 py-0.5 text-xs" onClick={() => setTrying(t)}>{tr("Thử")}</button></td>
              </tr>
            ))}</tbody>
          </table>
        )}
      </Card>
      {trying && <TryTool tool={trying} onClose={() => setTrying(null)} />}
    </>
  );
}

function McpServers() {
  const ws = useWorkspaceId();
  const queries = useQueryClient();
  const servers = useQuery({ queryKey: ["mcp", ws], queryFn: () => api.tools.listMcpServers({ workspaceId: ws }) });
  const [form, setForm] = useState({ name: "", url: "", authorization: "" });
  const add = useMutation({ mutationFn: () => api.tools.addMcpServer({ workspaceId: ws, ...form }), onSuccess: () => { setForm({ name: "", url: "", authorization: "" }); queries.invalidateQueries(); } });
  const remove = useMutation({ mutationFn: (id: string) => api.tools.removeMcpServer({ workspaceId: ws, serverId: id }), onSettled: () => queries.invalidateQueries() });
  return (
    <Card title="MCP server (Streamable HTTP)" className="mb-4">
      <ErrorBox error={add.error ? errorMessage(add.error) : remove.error ? errorMessage(remove.error) : null} />
      {servers.data?.servers.map((s) => (
        <div key={s.id} className="flex items-center gap-2 border-t border-line py-1.5 text-sm">
          <span className="mono font-medium">{s.name}__*</span><span className="flex-1 truncate text-fg-muted">{s.url}</span>{s.authHint && <span className="mono text-xs">{s.authHint}</span>}
          <button className="btn-ghost px-2 py-0.5 text-xs" onClick={() => remove.mutate(s.id)}>{tr("Gỡ")}</button>
        </div>
      ))}
      <div className="mt-2 grid grid-cols-[140px_1fr_1fr_auto] gap-2">
        <input className="input mono" placeholder={tr("tên (docs)")} value={form.name} onChange={(e) => setForm({ ...form, name: e.target.value })} />
        <input className="input mono" placeholder="https://…/mcp" value={form.url} onChange={(e) => setForm({ ...form, url: e.target.value })} />
        <input className="input mono" type="password" autoComplete="off" placeholder={tr("Authorization (tuỳ chọn)")} value={form.authorization} onChange={(e) => setForm({ ...form, authorization: e.target.value })} />
        <button className="btn-primary" disabled={!form.name || !form.url} onClick={() => add.mutate()}>{tr("Thêm")}</button>
      </div>
    </Card>
  );
}

function TryTool({ tool, onClose }: { tool: ToolInfo; onClose: () => void }) {
  const ws = useWorkspaceId();
  const [args, setArgs] = useState("{}");
  const [confirmSide, setConfirmSide] = useState(false);
  const run = useMutation({ mutationFn: () => api.tools.testTool({ workspaceId: ws, name: tool.name, argumentsJson: args, confirmSideEffect: confirmSide }) });
  return (
    <Sheet title={tr("Thử {name}", { name: tool.name })} onClose={onClose} wide>
      <div className="space-y-3 text-sm">
        <div className="text-fg-muted">{tool.description}</div>
        <Field label="JSON Schema"><Json value={tool.jsonSchema} /></Field>
        <Field label={tr("Tham số (JSON)")}><textarea className="input mono h-32 text-xs" value={args} onChange={(e) => setArgs(e.target.value)} /></Field>
        {tool.sideEffect && <label className="flex items-center gap-2 text-amber-700"><input type="checkbox" checked={confirmSide} onChange={(e) => setConfirmSide(e.target.checked)} /> {tr("Tool này thay đổi dữ liệu thật — tôi xác nhận chạy")}</label>}
        <ErrorBox error={run.error ? (errorReason(run.error) === "TOOL_CONFIRM_REQUIRED" ? tr("Cần xác nhận side effect.") : errorMessage(run.error)) : null} />
        <button className="btn-primary" disabled={run.isPending} onClick={() => run.mutate()}>{tr("Chạy")}</button>
        {run.data && <Field label={tr("Kết quả · {ms} ms", { ms: String(run.data.latencyMs) }) + (run.data.isError ? tr(" · lỗi") : "")}><Json value={run.data.resultJson} /></Field>}
      </div>
    </Sheet>
  );
}
