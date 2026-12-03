import { useMemo, useState } from "react";
import { Link, useNavigate } from "@tanstack/react-router";
import { useInfiniteQuery, useMutation, useQueryClient } from "@tanstack/react-query";
import { api, errorMessage, type TaskItem } from "@copilot/client";
import { cx, Empty, ErrorBox, Skeleton, t, useCan, useWorkspaceId } from "@copilot/ui";
import { CATEGORIES, categoryLabel, usePeople, useProjects } from "./taskData";

const PAGE = 100;

export function TaskList({ activeId }: { activeId?: string }) {
  const ws = useWorkspaceId();
  const can = useCan();
  const [projectId, setProjectId] = useState("");
  const [assignee, setAssignee] = useState("");
  const [category, setCategory] = useState("");
  const [search, setSearch] = useState("");
  const projects = useProjects();
  const { people, name } = usePeople();
  const items = useInfiniteQuery({
    queryKey: ["task-items", ws, projectId, assignee],
    queryFn: ({ pageParam }) => api.tasks.listTaskItems({ workspaceId: ws, projectId, assigneePersonId: assignee, afterId: pageParam, limit: PAGE }),
    initialPageParam: "",
    getNextPageParam: (last) => (last.items.length < PAGE ? undefined : last.items.at(-1)?.id),
    enabled: !!ws,
  });
  const all = useMemo(() => (items.data?.pages ?? []).flatMap((p) => p.items), [items.data]);
  const needle = search.trim().toLowerCase();
  const shown = all.filter((i) => (!category || i.statusCategory === category) && (!needle || `${i.key} ${i.title} ${i.status}`.toLowerCase().includes(needle)));
  const groups = [...CATEGORIES, ""].map((c) => ({ c, rows: shown.filter((i) => (c ? i.statusCategory === c : !CATEGORIES.includes(i.statusCategory as never))) })).filter((g) => g.rows.length > 0);
  return (
    <div className="p-3">
      {can("tasks.write") && <NewTask projectId={projectId} />}
      <div className="mb-3 grid grid-cols-2 gap-2">
        <input className="input col-span-2" placeholder={t("Tìm theo key, tiêu đề, trạng thái")} value={search} onChange={(e) => setSearch(e.target.value)} />
        <select className="input" value={projectId} onChange={(e) => setProjectId(e.target.value)} aria-label={t("Dự án")}>
          <option value="">{t("Mọi dự án")}</option>
          {projects.map((p) => <option key={p.id} value={p.id}>{p.key} · {p.name}</option>)}
        </select>
        <select className="input" value={assignee} onChange={(e) => setAssignee(e.target.value)} aria-label={t("Người làm")}>
          <option value="">{t("Mọi người")}</option>
          {people.map((p) => <option key={p.id} value={p.id}>{name(p.id)}</option>)}
        </select>
        <select className="input col-span-2" value={category} onChange={(e) => setCategory(e.target.value)} aria-label={t("Nhóm trạng thái")}>
          <option value="">{t("Mọi trạng thái")}</option>
          {CATEGORIES.map((c) => <option key={c} value={c}>{categoryLabel(c)}</option>)}
        </select>
      </div>
      <ErrorBox error={items.error ? errorMessage(items.error) : null} />
      {items.isLoading ? <Skeleton rows={6} /> : groups.length === 0 ? <Empty>{t("Chưa có task nào.")}</Empty> : groups.map((g) => (
        <div key={g.c || "other"} className="mb-4">
          <div className="mb-1 flex items-center gap-2 px-1 text-[11px] font-semibold uppercase tracking-wide text-fg-subtle">{categoryLabel(g.c)}<span>{g.rows.length}</span></div>
          {g.rows.map((i) => <Row key={i.id} item={i} active={i.id === activeId} assignee={name(i.assigneePersonId)} />)}
        </div>
      ))}
      {items.hasNextPage && <button className="btn-ghost w-full" disabled={items.isFetchingNextPage} onClick={() => void items.fetchNextPage()}>{t("Tải thêm")}</button>}
    </div>
  );
}

function Row({ item, active, assignee }: { item: TaskItem; active: boolean; assignee: string }) {
  return (
    <Link to="/i/$itemId" params={{ itemId: item.id }}
      className={cx("block rounded-md px-2 py-1.5 text-sm hover:bg-surface-2", active && "bg-surface-2")}>
      <div className="flex items-center gap-2">
        <span className="mono shrink-0 text-xs text-fg-muted">{item.key}</span>
        <span className="min-w-0 flex-1 truncate">{item.title}</span>
      </div>
      <div className="mt-0.5 flex gap-2 text-xs text-fg-subtle">
        <span>{item.status || "—"}</span>
        {item.priority && <span>{item.priority}</span>}
        {assignee && <span className="truncate">{assignee}</span>}
        {item.deletedRemoteAt && <span className="text-danger">{t("Đã xoá ở nguồn")}</span>}
      </div>
    </Link>
  );
}

function NewTask({ projectId }: { projectId: string }) {
  const ws = useWorkspaceId();
  const [title, setTitle] = useState("");
  const queries = useQueryClient();
  const navigate = useNavigate();
  const create = useMutation({
    mutationFn: () => api.tasks.createTaskItem({ workspaceId: ws, title: title.trim(), projectId, statusCategory: "todo" }),
    onSuccess: (r) => {
      setTitle("");
      void queries.invalidateQueries({ queryKey: ["task-items", ws] });
      if (r.item) void navigate({ to: "/i/$itemId", params: { itemId: r.item.id } });
    },
  });
  return (
    <form className="mb-3" onSubmit={(e) => { e.preventDefault(); if (title.trim()) create.mutate(); }}>
      <ErrorBox error={create.error ? errorMessage(create.error) : null} />
      <div className="flex gap-2">
        <input className="input flex-1" placeholder={t("Task mới…")} value={title} onChange={(e) => setTitle(e.target.value)} />
        <button className="btn-primary" disabled={!title.trim() || create.isPending}>{t("Tạo")}</button>
      </div>
    </form>
  );
}
