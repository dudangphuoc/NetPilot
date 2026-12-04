import { useState } from "react";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { Trash2 } from "lucide-react";
import { api, errorMessage } from "@copilot/client";
import { Card, Empty, ErrorBox, Field, OnceSecret, RelTime, Skeleton, t } from "@copilot/ui";
import { useProject } from "./ProjectScope";

function mcpUrl(): string {
  return `${window.location.origin}/mcp`;
}

function serverName(key: string): string {
  return `copilot-${key.toLowerCase().replace(/[^a-z0-9-]/g, "-")}`;
}

export function ProjectSettingsMcp() {
  return <>
    <McpKeys />
    <McpSnippets />
    <McpServers />
  </>;
}

function McpKeys() {
  const project = useProject();
  const queries = useQueryClient();
  const [name, setName] = useState("");
  const [token, setToken] = useState("");
  const keys = useQuery({ queryKey: ["api-keys"], queryFn: () => api.identity.listApiKeys({}) });
  const reload = () => void queries.invalidateQueries({ queryKey: ["api-keys"] });
  const create = useMutation({
    mutationFn: () => api.identity.createApiKey({ name: name.trim(), keyWorkspaceId: project.workspaceId }),
    onSuccess: (r) => { setToken(r.token); setName(""); reload(); },
  });
  const revoke = useMutation({ mutationFn: (keyId: string) => api.identity.revokeApiKey({ keyId }), onSuccess: reload });
  const rows = (keys.data?.keys ?? []).filter((k) => k.keyWorkspaceId === project.workspaceId && !k.revokedAt);
  return (
    <Card title={t("MCP của project")}>
      <div className="flex flex-col gap-3">
      <Field label={t("URL MCP")}><code className="input mono block select-all">{mcpUrl()}</code></Field>
      <ErrorBox error={keys.error ? errorMessage(keys.error) : create.error ? errorMessage(create.error) : revoke.error ? errorMessage(revoke.error) : null} />
      {token && <OnceSecret value={token} onDone={() => setToken("")} />}
      <form className="flex gap-2" onSubmit={(e) => { e.preventDefault(); if (name.trim()) create.mutate(); }}>
        <input className="input flex-1" value={name} placeholder={t("Tên key, ví dụ: laptop Claude Code")} onChange={(e) => setName(e.target.value)} />
        <button className="btn-primary" disabled={!name.trim() || create.isPending}>{t("Tạo key")}</button>
      </form>
      {keys.isLoading ? <Skeleton rows={2} /> : rows.length === 0 ? <Empty>{t("Chưa có key nào cho project này.")}</Empty> : (
        <ul className="divide-y divide-line text-sm">
          {rows.map((k) => (
            <li key={k.keyId} className="flex items-center gap-2 py-1.5">
              <span className="min-w-0 flex-1 truncate">{k.name}</span>
              <span className="mono text-xs text-fg-subtle">{k.hint}</span>
              <span className="text-xs text-fg-subtle">{k.lastUsedAt ? <>{t("Dùng")} <RelTime at={k.lastUsedAt} /></> : t("Chưa dùng")}</span>
              <button className="btn-ghost px-2" disabled={revoke.isPending} onClick={() => revoke.mutate(k.keyId)} title={t("Thu hồi")} aria-label={t("Thu hồi")}><Trash2 size={14} /></button>
            </li>
          ))}
        </ul>
      )}
      </div>
    </Card>
  );
}

function McpSnippets() {
  const project = useProject();
  const name = serverName(project.key);
  const claude = `claude mcp add --transport http ${name} ${mcpUrl()} --header "Authorization: Bearer <API_KEY>"`;
  const codex = `[mcp_servers.${name.replace(/-/g, "_")}]\nurl = "${mcpUrl()}"\nbearer_token_env_var = "COPILOT_API_KEY"`;
  return (
    <Card title={t("Cấu hình agent")}>
      <div className="space-y-3 text-sm">
        <Field label={t("Claude Code")}><pre className="input mono overflow-x-auto whitespace-pre text-xs">{claude}</pre></Field>
        <Field label={t("Codex (~/.codex/config.toml, đặt key vào biến COPILOT_API_KEY)")}><pre className="input mono overflow-x-auto whitespace-pre text-xs">{codex}</pre></Field>
      </div>
    </Card>
  );
}

function McpServers() {
  const { workspaceId } = useProject();
  const queries = useQueryClient();
  const globals = useQuery({ queryKey: ["global-mcp"], queryFn: () => api.tools.listGlobalMcpServers({}) });
  const links = useQuery({ queryKey: ["mcp-links", workspaceId], queryFn: () => api.tools.listWorkspaceMcpLinks({ workspaceId }) });
  const save = useMutation({
    mutationFn: (serverIds: string[]) => api.tools.setWorkspaceMcpLinks({ workspaceId, serverIds }),
    onSuccess: (r) => queries.setQueryData(["mcp-links", workspaceId], { serverIds: r.serverIds }),
  });
  const linked = new Set(links.data?.serverIds ?? []);
  const toggle = (id: string, on: boolean) => save.mutate(on ? [...linked, id] : [...linked].filter((x) => x !== id));
  const rows = globals.data?.servers ?? [];
  const error = globals.error ?? links.error ?? save.error;
  return (
    <Card title={t("MCP server cho BOT")}>
      <ErrorBox error={error ? errorMessage(error) : null} />
      {globals.isLoading || links.isLoading ? <Skeleton rows={2} /> : rows.length === 0 ? <Empty>{t("Chưa có MCP server chung. Nhờ quản trị tích hợp thêm ở Cài đặt chung › Kết nối.")}</Empty> : (
        <ul className="divide-y divide-line text-sm">
          {rows.map((s) => (
            <li key={s.id} className="flex items-center gap-2 py-1.5">
              <input type="checkbox" checked={linked.has(s.id)} disabled={save.isPending} onChange={(e) => toggle(s.id, e.target.checked)} aria-label={s.name} />
              <span className="font-medium">{s.name}</span>
              <span className="mono min-w-0 flex-1 truncate text-xs text-fg-muted">{s.url}</span>
            </li>
          ))}
        </ul>
      )}
    </Card>
  );
}
