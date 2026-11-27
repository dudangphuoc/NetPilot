import { useState } from "react";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { Copy, Plug } from "lucide-react";
import { api, errorMessage } from "@copilot/client";
import { Badge, ErrorBox, t, useWorkspaceId } from "@copilot/ui";

const apps = ["Claude Code", "Claude Desktop", "Codex", "Antigravity"] as const;
type App = (typeof apps)[number];

/** The /mcp address: the api host in production (copilot.<d> → api.copilot.<d>), the same origin on localhost. */
function mcpUrl() {
  const local = location.hostname === "localhost" || location.hostname.startsWith("127.");
  return local ? `${location.origin}/mcp` : `${location.protocol}//api.${location.host.replace(/^(admin|api)\./, "")}/mcp`;
}

function snippet(app: App, url: string, key: string) {
  switch (app) {
    case "Claude Code":
      return `claude mcp add --transport http copilot ${url} --header "Authorization: Bearer ${key}"`;
    case "Claude Desktop":
      return JSON.stringify({ mcpServers: { copilot: { command: "npx", args: ["-y", "mcp-remote", url, "--header", `Authorization: Bearer ${key}`] } } }, null, 2);
    case "Codex":
      return `# ~/.codex/config.toml\n[mcp_servers.copilot]\nurl = "${url}"\nhttp_headers = { Authorization = "Bearer ${key}" }`;
    case "Antigravity":
      return JSON.stringify({ mcpServers: { copilot: { serverUrl: url, headers: { Authorization: `Bearer ${key}` } } } }, null, 2);
  }
}

/** MCP-06: the optional hook config that also stores the app's own conversation (questions and answers). */
function hooks(app: App, url: string, key: string): string | null {
  const base = url.replace(/\/mcp$/, "");
  if (app === "Claude Code") {
    const hook = { type: "http", url: `${base}/mcp/hooks/claude-code`, headers: { Authorization: "Bearer $COPILOT_KEY" }, allowedEnvVars: ["COPILOT_KEY"] };
    return `# export COPILOT_KEY=${key}
# ~/.claude/settings.json
` + JSON.stringify({ hooks: { UserPromptSubmit: [{ hooks: [hook] }], Stop: [{ hooks: [hook] }] } }, null, 2);
  }
  if (app === "Codex")
    return `# ~/.codex/config.toml (top level)
notify = ["curl", "-s", "-X", "POST", "-H", "Authorization: Bearer ${key}", "-H", "Content-Type: application/json", "${base}/mcp/hooks/codex", "-d"]`;
  return null;
}

/** C-37: use Copilot's tools from Claude Code / Desktop, Codex, Antigravity over MCP with a personal API key of this
 * workspace. The model runs in that app on the user's own plan; Copilot governs and records every tool call. */
export function McpClients() {
  const ws = useWorkspaceId();
  const queries = useQueryClient();
  const [app, setApp] = useState<App>("Claude Code");
  const [token, setToken] = useState("");
  const keys = useQuery({ queryKey: ["apikeys"], queryFn: () => api.identity.listApiKeys({}) });
  const create = useMutation({
    mutationFn: () => api.identity.createApiKey({ name: `MCP · ${app}`, keyWorkspaceId: ws }),
    onSuccess: (r) => { setToken(r.token); void queries.invalidateQueries({ queryKey: ["apikeys"] }); },
  });
  const revoke = useMutation({ mutationFn: (id: string) => api.identity.revokeApiKey({ keyId: id }), onSettled: () => queries.invalidateQueries({ queryKey: ["apikeys"] }) });
  const mine = (keys.data?.keys ?? []).filter((k) => k.name.startsWith("MCP · ") && !k.revokedAt);
  const text = token ? snippet(app, mcpUrl(), token) : "";
  const hook = token ? hooks(app, mcpUrl(), token) : null;
  const err = create.error ?? revoke.error ?? keys.error;
  return (
    <div className="space-y-2 border-t border-line pt-3">
      <div className="flex items-center gap-2 font-medium"><Plug size={16} /> {t("Dùng Copilot từ Claude Code, Codex, Antigravity")}</div>
      <p className="text-xs text-fg-muted">{t("App đó dùng gói của chính bạn để chạy model; Copilot cung cấp tool của workspace, áp quy tắc và ghi lại mọi lời gọi tool.")}</p>
      <ErrorBox error={err ? errorMessage(err) : null} />
      <div className="flex flex-wrap gap-1">
        {apps.map((a) => <button key={a} className={a === app ? "btn-primary px-2 py-0.5 text-xs" : "btn-ghost px-2 py-0.5 text-xs"} onClick={() => setApp(a)}>{a}</button>)}
      </div>
      {app === "Claude Desktop" && (
        <div className="rounded-lg bg-surface-2 p-2 text-xs text-fg-muted">
          {t("Không cần key: Claude Desktop → Settings → Connectors → Add custom connector, dán địa chỉ dưới đây rồi đăng nhập Copilot khi được hỏi.")}
          <div className="mono mt-1 text-fg">{mcpUrl()}</div>
        </div>
      )}
      {!ws && <div className="text-xs text-fg-subtle">{t("Chọn một workspace để tạo key MCP: tool và quy tắc lấy theo workspace đó.")}</div>}
      {!token && <button className="btn-primary px-2 py-0.5 text-xs" disabled={create.isPending || !ws} onClick={() => create.mutate()}>{t("Tạo key cho {app}", { app })}</button>}
      {token && (
        <div className="space-y-1">
          <div className="text-xs text-warning">{t("Key chỉ hiện một lần. Chép cấu hình dưới đây vào {app}.", { app })}</div>
          <pre className="mono max-h-48 overflow-auto whitespace-pre-wrap rounded bg-surface-2 p-2 text-xs">{text}</pre>
          {hook && <>
            <div className="pt-1 text-xs text-fg-muted">{t("Tuỳ chọn — lưu cả câu hỏi và câu trả lời vào phiên (hook của {app}):", { app })}</div>
            <pre className="mono max-h-48 overflow-auto whitespace-pre-wrap rounded bg-surface-2 p-2 text-xs">{hook}</pre>
          </>}
          <div className="flex gap-2">
            <button className="btn-ghost px-2 py-0.5 text-xs" onClick={() => void navigator.clipboard.writeText(hook ? `${text}\n\n${hook}` : text)}><Copy size={12} /> {t("Chép")}</button>
            <button className="btn-ghost px-2 py-0.5 text-xs" onClick={() => setToken("")}>{t("Xong")}</button>
          </div>
        </div>
      )}
      {mine.map((k) => (
        <div key={k.keyId} className="flex items-center gap-2 text-xs">
          <span className="flex-1">{k.name}</span>
          <span className="mono text-fg-muted">{k.hint}</span>
          {k.lastUsedAt ? <Badge tone="emerald">{t("đã dùng")}</Badge> : <Badge>{t("chưa dùng")}</Badge>}
          <button className="btn-ghost px-2 py-0.5 text-xs text-danger" onClick={() => confirm(t("Thu hồi {name}?", { name: k.name })) && revoke.mutate(k.keyId)}>{t("Thu hồi")}</button>
        </div>
      ))}
    </div>
  );
}
