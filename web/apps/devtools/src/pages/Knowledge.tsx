import { useRef, useState } from "react";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { api, errorMessage, type KnowledgeSource } from "@copilot/client";
import { Badge, Card, Empty, ErrorBox, PageHeader, RelTime, Sheet, Skeleton, Stat, StatusBadge, t, Tabs, useWorkspaceId } from "@copilot/ui";
import { ForceGraph } from "./ForceGraph";

const tone: Record<string, string> = { queued: "pending", processing: "running", ready: "completed", failed: "failed" };

/** Knowledge (C-31): documents → chunks with bge-m3 embeddings (pgvector) → entity graph (Apache AGE); what the
 * expert's knowledge_search sees. */
export function Knowledge() {
  const [tab, setTab] = useState<"sources" | "search" | "graph">("sources");
  return (
    <>
      <PageHeader title={t("Tri thức")}>{t("Tài liệu → chunk → embedding bge-m3 (pgvector) → đồ thị thực thể (Apache AGE). Chuyên gia tra cứu bằng knowledge_search và trích nguồn.")}</PageHeader>
      <Tabs tabs={[{ key: "sources", label: t("Nguồn") }, { key: "search", label: t("Tìm thử") }, { key: "graph", label: t("Đồ thị") }]} value={tab} onChange={setTab} />
      {tab === "sources" && <Sources />}
      {tab === "search" && <SearchTry />}
      {tab === "graph" && <GraphTab />}
    </>
  );
}

function Sources() {
  const ws = useWorkspaceId();
  const queries = useQueryClient();
  const [threads, setThreads] = useState(false);
  const [open, setOpen] = useState<string | null>(null);
  const [uploadError, setUploadError] = useState<string | null>(null);
  const picker = useRef<HTMLInputElement>(null);
  const list = useQuery({ queryKey: ["kb", ws, threads], queryFn: () => api.knowledge.listSources({ workspaceId: ws, includeThreads: threads }),
    refetchInterval: (q) => (q.state.data?.sources.some((s) => s.status === "queued" || s.status === "processing") ? 2000 : false) });
  const act = useMutation({
    mutationFn: async ({ id, kind }: { id: string; kind: "delete" | "redo" }) => {
      if (kind === "delete") await api.knowledge.deleteSource({ workspaceId: ws, sourceId: id }); else await api.knowledge.reprocessSource({ workspaceId: ws, sourceId: id });
    },
    onSettled: () => queries.invalidateQueries({ queryKey: ["kb"] }),
  });
  const upload = async (files: FileList) => {
    setUploadError(null);
    for (const f of Array.from(files)) {
      try {
        const r = await api.files.upload({ workspaceId: ws, name: f.name, mediaType: f.type, content: new Uint8Array(await f.arrayBuffer()) });
        await api.knowledge.addSource({ workspaceId: ws, fileId: r.file!.id });
      } catch (e) { setUploadError(`${f.name}: ${errorMessage(e)}`); }
    }
    void queries.invalidateQueries({ queryKey: ["kb"] });
  };
  const rows = list.data?.sources ?? [];
  return (
    <>
      <div className="mb-4 grid gap-3 sm:grid-cols-4">
        <Stat label={t("Nguồn")} value={rows.length} />
        <Stat label="Chunk" value={rows.reduce((n, s) => n + s.chunks, 0)} />
        <Stat label={t("Thực thể")} value={rows.reduce((n, s) => n + s.entities, 0)} />
        <Stat label={t("Quan hệ")} value={rows.reduce((n, s) => n + s.relations, 0)} />
      </div>
      <Card fill title={t("Nguồn tri thức")} actions={<div className="flex items-center gap-3">
        <label className="flex items-center gap-1.5 text-xs text-fg-muted"><input type="checkbox" checked={threads} onChange={(e) => setThreads(e.target.checked)} />{t("Gồm file đính kèm trong chat")}</label>
        <input ref={picker} type="file" multiple hidden onChange={(e) => { if (e.target.files) void upload(e.target.files); e.target.value = ""; }} />
        <button className="btn-primary" onClick={() => picker.current?.click()}>{t("Nạp tài liệu")}</button></div>}>
        <ErrorBox error={uploadError ?? (list.error ? errorMessage(list.error) : act.error ? errorMessage(act.error) : null)} />
        {list.isLoading ? <Skeleton /> : rows.length === 0 ? <Empty>{t("Chưa có tài liệu — nạp PDF, Word, Excel, CSV, Markdown hoặc text.")}</Empty> : (
          <table className="w-full text-sm">
            <thead className="text-left text-xs text-fg-muted"><tr><th className="pb-2">{t("Tài liệu")}</th><th>{t("Trạng thái")}</th><th className="text-right">Chunk</th><th className="text-right">{t("Thực thể")}</th><th className="text-right">{t("Quan hệ")}</th><th className="text-right">{t("Cập nhật")}</th><th /></tr></thead>
            <tbody>{rows.map((s) => (
              <tr key={s.id} className="cursor-pointer border-t border-line hover:bg-surface-2" onClick={() => setOpen(s.id)}>
                <td className="py-1.5">{s.name}{s.threadId && <Badge tone="violet">chat</Badge>}<div className="text-xs text-fg-subtle">{s.mediaType}</div></td>
                <td><StatusBadge status={tone[s.status] ?? s.status} />{s.stage && <span className="ml-1 text-xs text-fg-muted">{s.stage}</span>}{s.error && <div className="text-xs text-danger">{s.error}</div>}</td>
                <td className="text-right tabular-nums">{s.chunks}</td><td className="text-right tabular-nums">{s.entities}</td><td className="text-right tabular-nums">{s.relations}</td>
                <td className="text-right text-xs text-fg-muted"><RelTime at={s.updatedAt} /></td>
                <td className="whitespace-nowrap text-right" onClick={(e) => e.stopPropagation()}>
                  {s.status !== "processing" && <button className="btn-ghost px-2 py-0.5 text-xs" onClick={() => act.mutate({ id: s.id, kind: "redo" })}>{t("Xử lý lại")}</button>}
                  <button className="btn-ghost px-2 py-0.5 text-xs text-danger" onClick={() => confirm(t("Xoá {name}?", { name: s.name })) && act.mutate({ id: s.id, kind: "delete" })}>{t("Xoá")}</button>
                </td>
              </tr>
            ))}</tbody>
          </table>
        )}
      </Card>
      {open && <SourceSheet id={open} onClose={() => setOpen(null)} />}
    </>
  );
}

function SourceSheet({ id, onClose }: { id: string; onClose: () => void }) {
  const ws = useWorkspaceId();
  const q = useQuery({ queryKey: ["kb-source", id], queryFn: () => api.knowledge.getSource({ workspaceId: ws, sourceId: id }) });
  const s: KnowledgeSource | undefined = q.data?.source;
  return (
    <Sheet title={s?.name ?? "…"} onClose={onClose} wide>
      <ErrorBox error={q.error ? errorMessage(q.error) : null} />
      {s && <div className="mb-3 text-sm text-fg-muted">{t("{c} chunk · {e} thực thể · {r} quan hệ · embedding {d} chiều", { c: s.chunks, e: s.entities, r: s.relations, d: q.data?.chunks[0]?.dimensions ?? 0 })}</div>}
      <div className="space-y-3">
        {q.data?.chunks.map((c) => (
          <div key={c.id} className="rounded-md border border-line p-2">
            <div className="mb-1 flex items-center gap-2 text-xs text-fg-muted"><Badge>#{c.ordinal}</Badge>{t("‖v‖ = {n}", { n: c.norm.toFixed(3) })}
              <span className="ml-auto flex h-5 items-end gap-px" title={t("16 giá trị đầu của vector")}>{c.preview.map((v, i) => (
                <span key={i} className={v >= 0 ? "w-1.5 bg-sky-500" : "w-1.5 bg-rose-500"} style={{ height: `${Math.min(100, Math.abs(v) * 600)}%` }} />
              ))}</span>
            </div>
            <div className="whitespace-pre-wrap text-sm">{c.text}</div>
          </div>
        ))}
      </div>
    </Sheet>
  );
}

function SearchTry() {
  const ws = useWorkspaceId();
  const [query, setQuery] = useState("");
  const search = useMutation({ mutationFn: () => api.knowledge.search({ workspaceId: ws, query, limit: 8 }) });
  return (
    <Card fill title={t("Tìm như chuyên gia (knowledge_search)")}>
      <form className="mb-3 flex gap-2" onSubmit={(e) => { e.preventDefault(); if (query.trim()) search.mutate(); }}>
        <input className="input flex-1" value={query} onChange={(e) => setQuery(e.target.value)} placeholder={t("Câu hỏi, ví dụ: được nghỉ phép bao nhiêu ngày?")} />
        <button className="btn-primary" disabled={!query.trim() || search.isPending}>{t("Tìm")}</button>
      </form>
      <ErrorBox error={search.error ? errorMessage(search.error) : null} />
      {search.data && search.data.hits.length === 0 && <Empty>{t("Không có đoạn nào khớp.")}</Empty>}
      <div className="space-y-2">
        {search.data?.hits.map((h, i) => (
          <div key={h.chunkId} className="rounded-md border border-line p-2 text-sm">
            <div className="mb-1 flex items-center gap-2 text-xs"><Badge tone="sky">[{i + 1}]</Badge><span className="font-medium">{h.sourceName}</span><span className="text-fg-muted">#{h.ordinal}</span>
              <span className="ml-auto flex items-center gap-1 text-fg-muted"><span className="h-1.5 w-20 rounded bg-surface-2"><span className="block h-1.5 rounded bg-emerald-500" style={{ width: `${Math.max(0, h.score) * 100}%` }} /></span>{h.score.toFixed(3)}</span></div>
            <div className="line-clamp-4 whitespace-pre-wrap text-fg-muted">{h.text}</div>
          </div>
        ))}
      </div>
      {(search.data?.facts.length ?? 0) > 0 && (
        <div className="mt-3"><div className="mb-1 text-xs font-medium text-fg-muted">{t("Từ đồ thị")}</div>
          <div className="flex flex-wrap gap-1">{search.data!.facts.map((f, i) => <Badge key={i} tone="violet">{f.from} —{f.relation}→ {f.to}</Badge>)}</div></div>
      )}
    </Card>
  );
}

function GraphTab() {
  const ws = useWorkspaceId();
  const q = useQuery({ queryKey: ["kb-graph", ws], queryFn: () => api.knowledge.getGraph({ workspaceId: ws, limit: 300 }) });
  return (
    <Card fill title={t("Đồ thị tri thức ({e} thực thể, {r} quan hệ)", { e: q.data?.entities ?? 0, r: q.data?.relations ?? 0 })}>
      <ErrorBox error={q.error ? errorMessage(q.error) : null} />
      {q.isLoading ? <Skeleton rows={6} /> : (q.data?.nodes.length ?? 0) === 0 ? <Empty>{t("Chưa có thực thể — nạp tài liệu để mô hình rút thực thể và quan hệ.")}</Empty>
        : <ForceGraph nodes={q.data!.nodes} edges={q.data!.edges} />}
      <p className="mt-2 text-xs text-fg-subtle">{t("Rê chuột vào một thực thể để xem quan hệ. Màu theo loại: người, tổ chức, sản phẩm, địa điểm, khái niệm, sự kiện, tài liệu.")}</p>
    </Card>
  );
}
