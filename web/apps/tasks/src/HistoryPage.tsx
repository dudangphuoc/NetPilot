import { useMemo, useState } from "react";
import { useInfiniteQuery, useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { api, errorMessage, errorReason, type TaskHistoryEntry } from "@copilot/client";
import { Badge, Empty, ErrorBox, PageHeader, RelTime, Skeleton, t, useWorkspaceId } from "@copilot/ui";
import { Markdown } from "./Markdown";
import { RichTextEditor } from "./editor/RichTextEditor";
import { usePeople, useProjects } from "./taskData";
import { useProjectCan } from "./projectCan";

const PAGE = 50;
const MANUAL = ["plan", "decision", "note"] as const;
const KINDS = ["", ...MANUAL, "task", "pr", "review", "merge", "release"] as const;

export function kindLabel(kind: string): string {
  const base = kind.split(".")[0];
  const label = base === "plan" ? t("Kế hoạch") : base === "decision" ? t("Quyết định") : base === "note" ? t("Ghi chú") : base === "task" ? t("Task")
    : base === "pr" ? t("Pull request") : base === "review" ? t("Review") : base === "merge" ? t("Merge") : base === "release" ? t("Release") : base;
  return kind.includes(".") ? `${label} · ${suffixLabel(kind.slice(base.length + 1))}` : label;
}

function suffixLabel(suffix: string): string {
  return suffix === "created" ? t("tạo") : suffix === "updated" ? t("cập nhật") : suffix === "pdf_exported" ? t("xuất PDF")
    : suffix === "linked" ? t("liên kết") : suffix === "submitted" ? t("gửi") : suffix === "published" ? t("phát hành") : suffix;
}

function kindTone(kind: string): "slate" | "sky" | "amber" | "violet" | "emerald" {
  const base = kind.split(".")[0];
  return base === "decision" ? "amber" : base === "plan" ? "sky" : base === "note" ? "slate" : base === "merge" || base === "release" ? "emerald" : "violet";
}

function useTaskOptions(projectId: string) {
  const ws = useWorkspaceId();
  const query = useQuery({
    queryKey: ["task-options", ws, projectId],
    queryFn: () => api.tasks.listTaskItems({ workspaceId: ws, projectId, limit: 200 }),
    enabled: !!ws, staleTime: 60_000,
  });
  return query.data?.items ?? [];
}

export function HistoryPage() {
  const ws = useWorkspaceId();
  const can = useProjectCan();
  const projects = useProjects();
  const [projectId, setProjectId] = useState("");
  const [itemId, setItemId] = useState("");
  const [kind, setKind] = useState("");
  const [text, setText] = useState("");
  const [query, setQuery] = useState("");
  const items = useTaskOptions(projectId);
  const keys = useMemo(() => new Map(items.map((i) => [i.id, i.key])), [items]);
  const timeline = useInfiniteQuery({
    queryKey: ["task-timeline", ws, projectId, itemId, kind],
    queryFn: ({ pageParam }) => api.tasksHistory.listTaskTimeline({ workspaceId: ws, projectId, itemId, kind, beforeId: pageParam, limit: PAGE }),
    initialPageParam: "",
    getNextPageParam: (last) => (last.entries.length < PAGE ? undefined : last.entries.at(-1)?.id),
    enabled: !!ws && !query,
  });
  const found = useQuery({
    queryKey: ["task-history-search", ws, projectId, query],
    queryFn: () => api.tasksHistory.searchTaskHistory({ workspaceId: ws, query, projectId, limit: 100 }),
    enabled: !!ws && !!query,
  });
  const rows = query ? found.data?.entries ?? [] : (timeline.data?.pages ?? []).flatMap((p) => p.entries);
  const loading = query ? found.isLoading : timeline.isLoading;
  const error = query ? found.error : timeline.error;
  return (
    <div className="page">
      <div className="page-body">
      <PageHeader title={t("Lịch sử")}>{t("Dòng thời gian của dự án và task: kế hoạch, quyết định, ghi chú cùng các mục tự sinh từ task, PR, merge, release.")}</PageHeader>
      <div className="filter-row">
        <select className="input w-auto min-w-48" value={projectId} onChange={(e) => { setProjectId(e.target.value); setItemId(""); }} aria-label={t("Dự án")}>
          <option value="">{t("Mọi dự án")}</option>
          {projects.map((p) => <option key={p.id} value={p.id}>{p.key} · {p.name}</option>)}
        </select>
        <select className="input w-auto min-w-48" value={itemId} onChange={(e) => setItemId(e.target.value)} aria-label={t("Task")} disabled={!!query}>
          <option value="">{t("Mọi task")}</option>
          {items.map((i) => <option key={i.id} value={i.id}>{i.key} · {i.title}</option>)}
        </select>
        <select className="input w-auto" value={kind} onChange={(e) => setKind(e.target.value)} aria-label={t("Loại")} disabled={!!query}>
          {KINDS.map((k) => <option key={k || "all"} value={k}>{k ? kindLabel(k) : t("Mọi loại")}</option>)}
        </select>
        <form className="flex min-w-64 flex-1 gap-2" onSubmit={(e) => { e.preventDefault(); setQuery(text.trim()); }}>
          <input className="input flex-1" placeholder={t("Tìm trong lịch sử (vì sao quyết định…)")} value={text} onChange={(e) => setText(e.target.value)} />
          <button className="btn-ghost" disabled={!text.trim()}>{t("Tìm")}</button>
          {query && <button type="button" className="btn-ghost" onClick={() => { setText(""); setQuery(""); }}>{t("Xoá tìm")}</button>}
        </form>
      </div>
      {can("tasks.write") && !query && <AddEntry projectId={projectId} itemId={itemId} />}
      <ErrorBox error={error ? errorMessage(error) : null} />
      {loading ? <Skeleton rows={6} /> : rows.length === 0 ? <Empty>{query ? t("Không tìm thấy mục nào.") : t("Chưa có mục nào.")}</Empty> : (
        <ol className="space-y-2">{rows.map((e) => <Entry key={e.id} entry={e} taskKey={keys.get(e.itemId) ?? refKey(e.refJson)} />)}</ol>
      )}
      {!query && timeline.hasNextPage && (
        <button className="btn-ghost w-full" disabled={timeline.isFetchingNextPage} onClick={() => void timeline.fetchNextPage()}>{t("Tải thêm")}</button>
      )}
      </div>
    </div>
  );
}

function refKey(json: string): string {
  try {
    const value = JSON.parse(json || "{}") as { key?: unknown };
    return typeof value.key === "string" ? value.key : "";
  } catch {
    return "";
  }
}

function AddEntry({ projectId, itemId }: { projectId: string; itemId: string }) {
  const ws = useWorkspaceId();
  const queries = useQueryClient();
  const [kind, setKind] = useState<string>("decision");
  const [body, setBody] = useState("");
  const add = useMutation({
    mutationFn: () => api.tasksHistory.addTaskHistoryEntry({ workspaceId: ws, kind, body, projectId, itemId }),
    onSuccess: () => { setBody(""); void queries.invalidateQueries({ queryKey: ["task-timeline", ws] }); },
  });
  return (
    <div className="card space-y-2">
      <ErrorBox error={add.error ? errorMessage(add.error) : null} />
      <div className="flex flex-wrap items-center gap-2 text-sm">
        <span className="text-fg-muted">{t("Thêm")}</span>
        <select className="input w-auto" value={kind} onChange={(e) => setKind(e.target.value)} aria-label={t("Loại")}>
          {MANUAL.map((k) => <option key={k} value={k}>{kindLabel(k)}</option>)}
        </select>
        <span className="text-xs text-fg-subtle">{itemId ? t("gắn với task đang chọn") : projectId ? t("gắn với dự án đang chọn") : t("cho cả workspace")}</span>
      </div>
      <RichTextEditor value={body} onChange={setBody} placeholder={t("Viết bằng Markdown…")} />
      <div className="flex justify-end">
        <button className="btn-primary" disabled={!body.trim() || add.isPending} onClick={() => add.mutate()}>{t("Lưu")}</button>
      </div>
    </div>
  );
}

function Entry({ entry, taskKey }: { entry: TaskHistoryEntry; taskKey: string }) {
  const ws = useWorkspaceId();
  const can = useProjectCan();
  const queries = useQueryClient();
  const { name } = usePeople();
  const [editing, setEditing] = useState(false);
  const [body, setBody] = useState(entry.body);
  const [showRevisions, setShowRevisions] = useState(false);
  const edit = useMutation({
    mutationFn: () => api.tasksHistory.editTaskHistoryEntry({ workspaceId: ws, id: entry.id, body, expectedRevision: entry.revision }),
    onSuccess: () => { setEditing(false); void queries.invalidateQueries({ queryKey: ["task-timeline", ws] }); void queries.invalidateQueries({ queryKey: ["task-history-search", ws] }); },
  });
  const conflict = edit.error && errorReason(edit.error) === "CONCURRENCY_CONFLICT";
  return (
    <li className="rounded-md border border-line bg-surface p-3">
      <div className="flex flex-wrap items-center gap-2 text-xs text-fg-muted">
        <Badge tone={kindTone(entry.kind)}>{kindLabel(entry.kind)}</Badge>
        {taskKey && <span className="mono">{taskKey}</span>}
        {entry.authorPersonId && <span>{name(entry.authorPersonId)}</span>}
        {entry.revision > 1 && <button className="underline" onClick={() => setShowRevisions(!showRevisions)}>{t("đã sửa {n} lần", { n: entry.revision - 1 })}</button>}
        <span className="ml-auto"><RelTime at={entry.at} /></span>
        {entry.editable && can("tasks.write") && !editing && <button className="btn-ghost px-2 py-0.5 text-xs" onClick={() => { setBody(entry.body); setEditing(true); }}>{t("Sửa")}</button>}
      </div>
      {editing ? (
        <div className="mt-2 space-y-2">
          {conflict ? <ErrorBox error={t("Mục vừa được sửa ở nơi khác. Tải lại để xem bản mới rồi sửa lại.")} /> : <ErrorBox error={edit.error ? errorMessage(edit.error) : null} />}
          <RichTextEditor value={body} onChange={setBody} />
          <div className="flex justify-end gap-2">
            <button className="btn-ghost" onClick={() => { setEditing(false); edit.reset(); }}>{t("Huỷ")}</button>
            <button className="btn-primary" disabled={!body.trim() || body === entry.body || edit.isPending} onClick={() => edit.mutate()}>{t("Lưu")}</button>
          </div>
        </div>
      ) : <div className="mt-1"><Markdown text={entry.body} /></div>}
      {showRevisions && <Revisions id={entry.id} />}
    </li>
  );
}

function Revisions({ id }: { id: string }) {
  const ws = useWorkspaceId();
  const detail = useQuery({ queryKey: ["task-history-entry", ws, id], queryFn: () => api.tasksHistory.getTaskHistoryEntry({ workspaceId: ws, id }), enabled: !!ws });
  const rows = detail.data?.revisions ?? [];
  return (
    <div className="mt-2 space-y-2 border-t border-line pt-2">
      <ErrorBox error={detail.error ? errorMessage(detail.error) : null} />
      {detail.isLoading ? <Skeleton rows={2} /> : rows.map((r) => (
        <div key={r.revision} className="rounded-md bg-surface-2 p-2">
          <div className="text-xs text-fg-subtle">{t("Bản {n}", { n: r.revision })} · <RelTime at={r.editedAt} /></div>
          <Markdown text={r.body} />
        </div>
      ))}
    </div>
  );
}
