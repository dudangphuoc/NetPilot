import { useState } from "react";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { Trash2 } from "lucide-react";
import { api, errorMessage } from "@copilot/client";
import { Card, Empty, ErrorBox, Skeleton, t } from "@copilot/ui";

const key = ["global-mcp"];

export function McpConnections() {
  const queries = useQueryClient();
  const list = useQuery({ queryKey: key, queryFn: () => api.tools.listGlobalMcpServers({}) });
  const [name, setName] = useState("");
  const [url, setUrl] = useState("");
  const [authorization, setAuthorization] = useState("");
  const reload = () => void queries.invalidateQueries({ queryKey: key });
  const add = useMutation({
    mutationFn: () => api.tools.saveGlobalMcpServer({ id: "", name: name.trim(), url: url.trim(), authorization: authorization.trim() }),
    onSuccess: () => { setName(""); setUrl(""); setAuthorization(""); reload(); },
  });
  const remove = useMutation({ mutationFn: (serverId: string) => api.tools.deleteGlobalMcpServer({ serverId }), onSuccess: reload });
  const rows = list.data?.servers ?? [];
  const error = list.error ?? add.error ?? remove.error;
  return (
    <Card title="MCP">
      <div className="flex flex-col gap-3">
        <ErrorBox error={error ? errorMessage(error) : null} />
        {list.isLoading ? <Skeleton rows={2} /> : rows.length === 0 ? <Empty>{t("Chưa có MCP server.")}</Empty> : (
          <ul className="divide-y divide-line text-sm">
            {rows.map((s) => (
              <li key={s.id} className="flex items-center gap-2 py-1.5">
                <span className="font-medium">{s.name}</span>
                <span className="mono min-w-0 flex-1 truncate text-xs text-fg-muted">{s.url}</span>
                {s.authHint && <span className="mono text-xs text-fg-subtle">{s.authHint}</span>}
                <button className="btn-ghost px-2" disabled={remove.isPending} onClick={() => remove.mutate(s.id)} title={t("Xoá")} aria-label={t("Xoá")}><Trash2 size={14} /></button>
              </li>
            ))}
          </ul>
        )}
        <form className="grid gap-2 text-sm sm:grid-cols-[minmax(0,1fr)_minmax(0,1fr)_minmax(0,1fr)_auto]" autoComplete="off" onSubmit={(e) => { e.preventDefault(); add.mutate(); }}>
          <input className="input" value={name} placeholder={t("Tên")} aria-label={t("Tên")} onChange={(e) => setName(e.target.value)} />
          <input className="input mono" value={url} placeholder="https://…/mcp" aria-label="URL" onChange={(e) => setUrl(e.target.value)} />
          <input className="input mono" type="password" value={authorization} placeholder="Authorization" aria-label="Authorization" autoComplete="new-password" onChange={(e) => setAuthorization(e.target.value)} />
          <button className="btn-primary" disabled={!name.trim() || !url.trim() || add.isPending}>{t("Thêm")}</button>
        </form>
      </div>
    </Card>
  );
}
