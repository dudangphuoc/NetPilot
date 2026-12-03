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
      <div className="mb-3 text-xs text-fg-muted">{t("Agent ngoài (Claude Code, Codex…) gọi tool task và tri thức của project qua MCP bằng API key gắn project. Key là của bạn và chỉ thấy project này.")}</div>
      <Field label={t("URL MCP")}><code className="input mono block select-all">{mcpUrl()}</code></Field>
      <ErrorBox error={keys.error ? errorMessage(keys.error) : create.error ? errorMessage(create.error) : revoke.error ? errorMessage(revoke.error) : null} />
      {token && <div className="my-3"><OnceSecret value={token} onDone={() => setToken("")} /></div>}
      <form className="my-3 flex gap-2" onSubmit={(e) => { e.preventDefault(); if (name.trim()) create.mutate(); }}>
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
  const [name, setName] = useState("");
  const [url, setUrl] = useState("");
  const [authorization, setAuthorization] = useState("");
  const servers = useQuery({ queryKey: ["project-mcp-servers", workspaceId], queryFn: () => api.tools.listMcpServers({ workspaceId }) });
  const reload = () => void queries.invalidateQueries({ queryKey: ["project-mcp-servers", workspaceId] });
  const add = useMutation({
    mutationFn: () => api.tools.addMcpServer({ workspaceId, name: name.trim(), url: url.trim(), authorization: authorization.trim() }),
    onSuccess: () => { setName(""); setUrl(""); setAuthorization(""); reload(); },
  });
  const remove = useMutation({ mutationFn: (serverId: string) => api.tools.removeMcpServer({ workspaceId, serverId }), onSuccess: reload });
  const rows = servers.data?.servers ?? [];
  return (
    <Card title={t("MCP server ngoài cho BOT")}>
      <div className="mb-3 text-xs text-fg-muted">{t("BOT của project gọi được tool của các MCP server này.")}</div>
      <ErrorBox error={servers.error ? errorMessage(servers.error) : add.error ? errorMessage(add.error) : remove.error ? errorMessage(remove.error) : null} />
      {servers.isLoading ? <Skeleton rows={2} /> : rows.length === 0 ? <Empty>{t("Chưa có MCP server nào.")}</Empty> : (
        <ul className="mb-3 divide-y divide-line text-sm">
          {rows.map((s) => (
            <li key={s.id} className="flex items-center gap-2 py-1.5">
              <span className="font-medium">{s.name}</span>
              <span className="mono min-w-0 flex-1 truncate text-xs text-fg-muted">{s.url}</span>
              {s.authHint && <span className="mono text-xs text-fg-subtle">{s.authHint}</span>}
              <button className="btn-ghost px-2" disabled={remove.isPending} onClick={() => remove.mutate(s.id)} title={t("Gỡ")} aria-label={t("Gỡ")}><Trash2 size={14} /></button>
            </li>
          ))}
        </ul>
      )}
      <form className="grid gap-2 sm:grid-cols-2" onSubmit={(e) => { e.preventDefault(); add.mutate(); }}>
        <Field label={t("Tên")}><input className="input" value={name} onChange={(e) => setName(e.target.value)} /></Field>
        <Field label={t("URL")}><input className="input mono" value={url} placeholder="https://…/mcp" onChange={(e) => setUrl(e.target.value)} /></Field>
        <div className="sm:col-span-2"><Field label={t("Header Authorization (tuỳ chọn)")}><input className="input mono" type="password" value={authorization} placeholder="Bearer …" onChange={(e) => setAuthorization(e.target.value)} /></Field></div>
        <div className="flex justify-end sm:col-span-2"><button className="btn-primary" disabled={!name.trim() || !url.trim() || add.isPending}>{t("Thêm")}</button></div>
      </form>
    </Card>
  );
}
