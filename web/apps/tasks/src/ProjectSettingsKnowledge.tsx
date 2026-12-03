import { useState } from "react";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { api, errorMessage, type KnowledgeConnector } from "@copilot/client";
import { Card, Empty, ErrorBox, Field, RelTime, Skeleton, StatusBadge, t } from "@copilot/ui";
import { useProject } from "./ProjectScope";

const FEED = "tasks-project";

export function ProjectSettingsKnowledge() {
  return <>
    <KnowledgeFeed />
    <KnowledgeStore />
    <KnowledgeSources />
    <KnowledgeSearch />
  </>;
}

function KnowledgeFeed() {
  const { workspaceId } = useProject();
  const queries = useQueryClient();
  const connectors = useQuery({ queryKey: ["project-knowledge-connectors", workspaceId], queryFn: () => api.knowledge.listConnectors({ workspaceId }) });
  const feed = connectors.data?.connectors.find((c) => c.name === FEED);
  const toggle = useMutation({
    mutationFn: (c: KnowledgeConnector) => api.knowledge.saveConnector({
      workspaceId, id: c.id, name: c.name, kind: c.kind, scope: c.scope, config: c.config, secret: "", cron: c.cron, timezone: c.timezone,
      enabled: !c.enabled, keepDeleted: c.keepDeleted, maxDocuments: c.maxDocuments, target: c.target, contextPackId: c.contextPackId,
    }),
    onSuccess: () => void queries.invalidateQueries({ queryKey: ["project-knowledge-connectors", workspaceId] }),
  });
  return (
    <Card title={t("Nạp tri thức project")}>
      <div className="mb-3 text-xs text-fg-muted">{t("README, mô tả task, bình luận và tài liệu release đã publish được nạp vào tri thức của project để BOT, Copilot soạn release và MCP tìm được.")}</div>
      <ErrorBox error={connectors.error ? errorMessage(connectors.error) : toggle.error ? errorMessage(toggle.error) : null} />
      {connectors.isLoading ? <Skeleton rows={2} /> : !feed ? <Empty>{t("Bộ nạp chưa chạy lần nào; nó tự tạo sau vài phút.")}</Empty> : (
        <div className="flex flex-wrap items-center gap-3 text-sm">
          <StatusBadge status={feed.enabled ? "enabled" : "disabled"} />
          <span className="text-fg-muted">{t("{n} tài liệu", { n: feed.documents })}</span>
          {feed.lastRun && <span className="text-xs text-fg-subtle">{t("Lần nạp cuối")} <RelTime at={feed.lastRun.startedAt} /></span>}
          <button className="btn-ghost ml-auto" disabled={toggle.isPending} onClick={() => toggle.mutate(feed)}>{feed.enabled ? t("Tắt nạp") : t("Bật nạp")}</button>
        </div>
      )}
    </Card>
  );
}

function KnowledgeStore() {
  const { workspaceId } = useProject();
  const queries = useQueryClient();
  const current = useQuery({ queryKey: ["project-knowledge-store", workspaceId], queryFn: () => api.knowledge.getWorkspaceStore({ workspaceId }) });
  const stores = useQuery({ queryKey: ["project-knowledge-stores", workspaceId], queryFn: () => api.knowledge.listStores({ workspaceId }) });
  const [storeId, setStoreId] = useState("");
  const move = useMutation({
    mutationFn: () => api.knowledge.setWorkspaceStore({ workspaceId, storeId }),
    onSuccess: () => { setStoreId(""); void queries.invalidateQueries({ queryKey: ["project-knowledge-store", workspaceId] }); },
  });
  const status = current.data?.status;
  return (
    <Card title={t("Kho vector")}>
      <ErrorBox error={current.error ? errorMessage(current.error) : stores.error ? errorMessage(stores.error) : move.error ? errorMessage(move.error) : null} />
      {current.isLoading ? <Skeleton rows={2} /> : status && (
        <div className="mb-3 text-sm">
          {t("Đang dùng")} <span className="font-medium">{status.storeName || t("Mặc định")}</span> · <StatusBadge status={status.state} />
          {status.state === "migrating" && <span className="ml-2 text-xs text-fg-muted">{t("Đang chuyển sang {name}: {done}/{total}", { name: status.targetStoreName, done: status.sourcesDone, total: status.sourcesTotal })}</span>}
          {status.error && <div className="text-xs text-danger">{status.error}</div>}
        </div>
      )}
      <div className="flex flex-wrap items-end gap-2">
        <div className="min-w-48 flex-1">
          <Field label={t("Chuyển sang kho")}>
            <select className="input" value={storeId} onChange={(e) => setStoreId(e.target.value)}>
              <option value="">{t("Chọn kho…")}</option>
              {(stores.data?.stores ?? []).filter((s) => s.id !== status?.storeId).map((s) => <option key={s.id} value={s.id}>{s.name} · {s.kind}</option>)}
            </select>
          </Field>
        </div>
        <button className="btn-primary" disabled={!storeId || move.isPending} onClick={() => move.mutate()}>{t("Chuyển kho")}</button>
      </div>
    </Card>
  );
}

function KnowledgeSources() {
  const { workspaceId } = useProject();
  const sources = useQuery({ queryKey: ["project-knowledge-sources", workspaceId], queryFn: () => api.knowledge.listSources({ workspaceId, scope: "workspace", limit: 20 }) });
  const rows = sources.data?.sources ?? [];
  return (
    <Card title={t("Tài liệu mới nhất")}>
      <ErrorBox error={sources.error ? errorMessage(sources.error) : null} />
      {sources.isLoading ? <Skeleton rows={3} /> : rows.length === 0 ? <Empty>{t("Chưa có tài liệu nào.")}</Empty> : (
        <ul className="divide-y divide-line text-sm">
          {rows.map((s) => (
            <li key={s.id} className="flex items-center gap-2 py-1.5">
              <span className="mono min-w-0 flex-1 truncate text-xs" title={s.name}>{s.externalId || s.name}</span>
              <span className="text-xs text-fg-subtle">{t("{n} đoạn", { n: s.chunks })}</span>
              <StatusBadge status={s.status} />
            </li>
          ))}
        </ul>
      )}
    </Card>
  );
}

function KnowledgeSearch() {
  const { workspaceId } = useProject();
  const [query, setQuery] = useState("");
  const search = useMutation({ mutationFn: () => api.knowledge.search({ workspaceId, query: query.trim(), limit: 5 }) });
  return (
    <Card title={t("Thử tìm")}>
      <form className="flex gap-2" onSubmit={(e) => { e.preventDefault(); if (query.trim()) search.mutate(); }}>
        <input className="input flex-1" value={query} placeholder={t("Câu hỏi về project…")} onChange={(e) => setQuery(e.target.value)} />
        <button className="btn-primary" disabled={!query.trim() || search.isPending}>{t("Tìm")}</button>
      </form>
      <ErrorBox error={search.error ? errorMessage(search.error) : null} />
      {search.data && (search.data.hits.length === 0 ? <div className="mt-3"><Empty>{t("Không có kết quả.")}</Empty></div> : (
        <ul className="mt-3 space-y-2 text-sm">
          {search.data.hits.map((h) => (
            <li key={h.chunkId} className="rounded-md border border-line p-2">
              <div className="mono mb-1 text-xs text-fg-subtle">{h.sourceName} · {h.score.toFixed(2)}</div>
              <div className="line-clamp-4 whitespace-pre-wrap">{h.text}</div>
            </li>
          ))}
        </ul>
      ))}
    </Card>
  );
}
