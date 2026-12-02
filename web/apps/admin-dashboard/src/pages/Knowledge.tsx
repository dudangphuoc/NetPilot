import { useRef, useState } from "react";
import { useInfiniteQuery, useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { Search, Upload } from "lucide-react";
import { api, errorMessage, type KnowledgeSource } from "@copilot/client";
import { Badge, Card, cx, Empty, ErrorBox, PageHeader, RelTime, Sheet, Skeleton, Stat, StatusBadge, t, Tabs, useSession, useWorkspaceId } from "@copilot/ui";
import { GraphTab } from "./graph/GraphTab";
import { ConnectorTab } from "./knowledge/ConnectorTab";
import { ContextTab } from "./knowledge/ContextTab";
import { shorten } from "./knowledge/ConnectorFormat";
import { StoreTab } from "./knowledge/StoreTab";
import { usePeople } from "./runView";

const tone: Record<string, string> = { queued: "pending", processing: "running", ready: "completed", failed: "failed" };

export function Knowledge() {
  const ws = useWorkspaceId();
  const [tab, setTab] = useState<"sources" | "search" | "graph" | "connectors" | "context" | "infra">("sources");
  return (
    <>
      <PageHeader title={t("Tri thức")}>{t("Tài liệu → chunk → embedding bge-m3 → store vector của workspace → đồ thị thực thể theo từng workspace. Chuyên gia tra cứu bằng knowledge_search và trích nguồn.")}</PageHeader>
      <div className="max-w-full shrink-0 overflow-x-auto">
        <Tabs tabs={[{ key: "sources", label: t("Nguồn") }, { key: "search", label: t("Tìm thử") }, { key: "graph", label: t("Đồ thị") }, { key: "connectors", label: t("Connector") }, { key: "context", label: t("Ngữ cảnh") }, { key: "infra", label: t("Hạ tầng") }]} value={tab} onChange={setTab} />
      </div>
      {tab === "sources" && <Sources />}
      {tab === "search" && <SearchTry />}
      {tab === "graph" && <GraphTab />}
      {tab === "connectors" && <ConnectorTab key={ws} />}
      {tab === "context" && <ContextTab key={ws} />}
      {tab === "infra" && <StoreTab key={ws} />}
    </>
  );
}

type Scope = "workspace" | "private" | "threads" | "instance";

function Sources() {
  const ws = useWorkspaceId();
  const { me } = useSession();
  const people = usePeople(ws);
  const queries = useQueryClient();
  const [scope, setScope] = useState<Scope>("workspace");
  const [search, setSearch] = useState("");
  const [open, setOpen] = useState<string | null>(null);
  const [uploadError, setUploadError] = useState<string | null>(null);
  const picker = useRef<HTMLInputElement>(null);
  const q = search.trim();
  const list = useInfiniteQuery({
    queryKey: ["kb", ws, scope, q],
    initialPageParam: null as KnowledgeSource | null,
    queryFn: ({ pageParam }) => api.knowledge.listSources({ workspaceId: ws, scope, query: q, limit: 50, beforeAt: pageParam?.createdAt, beforeId: pageParam?.id ?? "" }),
    getNextPageParam: (last) => (last.more ? last.sources.at(-1) ?? null : null),
    refetchInterval: (x) => (x.state.data?.pages.some((p) => p.sources.some((s) => s.status === "queued" || s.status === "processing")) ? 2000 : false),
  });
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
        await api.knowledge.addSource({ workspaceId: ws, fileId: r.file!.id, instanceWide: scope === "instance" });
      } catch (e) { setUploadError(`${f.name}: ${errorMessage(e)}`); }
    }
    if (scope !== "instance") setScope("workspace");
    void queries.invalidateQueries({ queryKey: ["kb"] });
  };
  const rows = list.data?.pages.flatMap((p) => p.sources) ?? [];
  const counts = list.data?.pages[0]?.counts;
  const tabs: { key: Scope; label: string; n?: number }[] = [
    { key: "workspace", label: t("Dùng chung"), n: counts?.workspace },
    { key: "private", label: t("Riêng tư của người dùng"), n: counts?.private },
    { key: "threads", label: t("Đính kèm hội thoại"), n: counts?.threads },
    ...(me.isInstanceAdmin ? [{ key: "instance" as const, label: t("Toàn hệ thống"), n: counts?.instance }] : []),
  ];
  const hint = scope === "workspace" ? t("Mọi thành viên workspace và chuyên gia đều tra cứu được.")
    : scope === "private" ? t("Mỗi người tự nạp trong Chat → Tài liệu của tôi; chỉ chính họ tra cứu được.")
    : scope === "instance" ? t("Mọi workspace đều tra cứu được — dùng cho tài liệu về người làm ra Copilot, dự án, giới thiệu chung.")
    : t("Tài liệu đính kèm trong một hội thoại; chỉ hội thoại đó tra cứu được.");
  return (
    <>
      <div className="mb-4 grid gap-3 sm:grid-cols-4">
        <Stat label={t("Dùng chung")} value={counts?.workspace ?? "—"} />
        <Stat label={t("Riêng tư")} value={counts?.private ?? "—"} />
        <Stat label={t("Đính kèm hội thoại")} value={counts?.threads ?? "—"} />
        <Stat label="Chunk" value={counts?.chunks ?? "—"} />
      </div>
      <div className="mb-3 flex flex-wrap items-center justify-between gap-3 border-b border-line">
        <nav className="-mb-px flex gap-4 text-sm">
          {tabs.map((x) => (
            <button key={x.key} onClick={() => setScope(x.key)} className={cx("border-b-2 pb-2", scope === x.key ? "border-primary text-fg" : "border-transparent text-fg-muted hover:text-fg")}>
              {x.label} <span className="text-xs tabular-nums text-fg-subtle">{x.n ?? ""}</span>
            </button>
          ))}
        </nav>
        <div className="mb-2 flex flex-wrap items-center gap-2">
          <div className="relative w-full sm:w-56">
            <Search size={14} className="absolute left-2.5 top-2 text-fg-subtle" />
            <input className="input h-8 py-0 pl-8 text-sm" placeholder={t("Tìm theo tên tài liệu…")} value={search} onChange={(e) => setSearch(e.target.value)} />
          </div>
          <input ref={picker} type="file" multiple hidden onChange={(e) => { if (e.target.files) void upload(e.target.files); e.target.value = ""; }} />
          <button className="btn-primary" onClick={() => picker.current?.click()}><Upload size={14} /> {scope === "instance" ? t("Nạp tài liệu toàn hệ thống") : t("Nạp tài liệu dùng chung")}</button>
        </div>
      </div>
      <p className="mb-3 text-xs text-fg-muted">{hint}</p>
      <ErrorBox error={uploadError ?? (list.error ? errorMessage(list.error) : act.error ? errorMessage(act.error) : null)} />
      <Card className="!p-0">
        {list.isLoading ? <div className="p-4"><Skeleton /></div> : rows.length === 0 ? <Empty>{q ? t("Không có tài liệu khớp.") : t("Chưa có tài liệu — nạp PDF, Word, Excel, CSV, Markdown hoặc text.")}</Empty> : (
          <table className="w-full text-sm">
            <thead className="border-b border-line text-left text-[11px] uppercase tracking-wide text-fg-subtle"><tr>
              <th className="px-4 py-2 font-medium">{t("Tài liệu")}</th><th className="hidden font-medium md:table-cell">{t("Nguồn")}</th>{scope === "private" && <th className="font-medium">{t("Chủ sở hữu")}</th>}
              <th className="font-medium">{t("Trạng thái")}</th><th className="text-right font-medium">Chunk</th><th className="hidden text-right font-medium sm:table-cell">{t("Thực thể")}</th>
              <th className="hidden text-right font-medium sm:table-cell">{t("Cập nhật")}</th><th className="px-4" /></tr></thead>
            <tbody>{rows.map((s) => (
              <tr key={s.id} className="cursor-pointer border-t border-line/60 hover:bg-surface-2" onClick={() => setOpen(s.id)}>
                <td className="px-4 py-2 max-sm:w-full max-sm:max-w-0"><div className="font-medium break-words">{s.name}</div><div className="text-xs text-fg-subtle">{s.mediaType}</div><div className="text-xs text-fg-muted md:hidden"><SourceOrigin s={s} /></div></td>
                <td className="hidden pr-3 text-xs text-fg-muted md:table-cell"><div className="max-w-56"><SourceOrigin s={s} /></div></td>
                {scope === "private" && <td className="text-xs text-fg-muted">{people.get(s.ownerUserId)?.name ?? s.ownerUserId.slice(0, 8)}</td>}
                <td><StatusBadge status={tone[s.status] ?? s.status} />{s.stage && <span className="ml-1 text-xs text-fg-muted">{s.stage}</span>}{s.error && <div className="text-xs text-danger">{s.error}</div>}</td>
                <td className="text-right tabular-nums">{s.chunks}</td><td className="hidden text-right tabular-nums sm:table-cell">{s.entities}</td>
                <td className="hidden text-right text-xs text-fg-muted sm:table-cell"><RelTime at={s.updatedAt} /></td>
                <td className="whitespace-nowrap px-4 text-right" onClick={(e) => e.stopPropagation()}>
                  {s.status !== "processing" && <button className="btn-ghost px-2 py-0.5 text-xs" onClick={() => act.mutate({ id: s.id, kind: "redo" })}>{t("Xử lý lại")}</button>}
                  <button className="btn-ghost px-2 py-0.5 text-xs text-danger" onClick={() => confirm(t("Xoá {name}?", { name: s.name })) && act.mutate({ id: s.id, kind: "delete" })}>{t("Xoá")}</button>
                </td>
              </tr>
            ))}</tbody>
          </table>
        )}
        {list.hasNextPage && <div className="border-t border-line p-2 text-center"><button className="btn-ghost text-sm" disabled={list.isFetchingNextPage} onClick={() => void list.fetchNextPage()}>{t("Tải thêm")}</button></div>}
      </Card>
      {open && <SourceSheet id={open} onClose={() => setOpen(null)} />}
    </>
  );
}

function SourceOrigin({ s }: { s: KnowledgeSource }) {
  if (!s.connectorId && !s.externalId) return <span>{t("Tải lên")}</span>;
  return (
    <span className="block min-w-0">
      <span className="block truncate font-medium text-fg">{s.connectorName || t("Connector đã gỡ")}</span>
      {s.externalId && <span className="block truncate mono" title={s.externalId}>{shorten(s.externalId)}</span>}
    </span>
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
    <Card title={t("Tìm như chuyên gia (knowledge_search)")}>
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
