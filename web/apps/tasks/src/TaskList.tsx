import { useMemo, useState } from "react";
import { useNavigate } from "@tanstack/react-router";
import { useInfiniteQuery, useMutation, useQueryClient } from "@tanstack/react-query";
import { api, errorMessage, errorReason } from "@copilot/client";
import { cx, ErrorBox, Skeleton, t, useCan, useWorkspaceId } from "@copilot/ui";
import { usePeople, useProjects } from "./taskData";
import { BACKLOG, usePatchItem, useSelectedSprint, useSprints } from "./SprintData";
import { SprintBar } from "./SprintBar";
import { BoardColumn } from "./BoardColumn";

const PAGE = 200;
const COLUMNS = ["todo", "in_progress", "done"] as const;

export function TaskList({ activeId, compact }: { activeId?: string; compact?: boolean }) {
  const can = useCan();
  const [projectId, setProjectId] = useState("");
  const [assignee, setAssignee] = useState("");
  const [search, setSearch] = useState("");
  const { name } = usePeople();
  const { sprints, byId, loading, error: sprintError } = useSprints();
  const [sprint, setSprint] = useSelectedSprint(sprints, loading);
  const items = useBoardItems(projectId, assignee, sprint);
  const patch = usePatchItem();
  const all = useMemo(() => (items.data?.pages ?? []).flatMap((p) => p.items), [items.data]);
  const needle = search.trim().toLowerCase();
  const shown = all.filter((i) => !needle || `${i.key} ${i.title} ${i.status}`.toLowerCase().includes(needle));
  const conflict = patch.error && errorReason(patch.error) === "CONCURRENCY_CONFLICT";
  return (
    <div className="p-3">
      <SprintBar sprints={sprints} value={sprint} onChange={setSprint} />
      {can("tasks.write") && <NewTask projectId={projectId || (byId.get(sprint)?.projectId ?? "")} sprintId={sprint === BACKLOG ? "" : sprint} />}
      <Filters compact={compact} search={search} onSearch={setSearch} projectId={projectId} onProject={setProjectId} assignee={assignee} onAssignee={setAssignee} />
      <ErrorBox error={sprintError ? errorMessage(sprintError) : items.error ? errorMessage(items.error) : null} />
      <ErrorBox error={conflict ? t("Task vừa được sửa ở nơi khác; bảng đã tải lại, thử lại.") : patch.error ? errorMessage(patch.error) : null} />
      {items.isLoading || !sprint ? <Skeleton rows={6} /> : (
        <div className={cx("grid gap-3", !compact && "md:grid-cols-3")}>
          {COLUMNS.map((c) => (
            <BoardColumn key={c} category={c} items={shown.filter((i) => i.statusCategory === c)} all={all} activeId={activeId} sprints={sprints}
              canWrite={can("tasks.write")} name={name} onPatch={(item, p) => patch.mutate({ item, patch: p })} />
          ))}
        </div>
      )}
      {items.hasNextPage && <button className="btn-ghost mt-2 w-full" disabled={items.isFetchingNextPage} onClick={() => void items.fetchNextPage()}>{t("Tải thêm")}</button>}
    </div>
  );
}

function useBoardItems(projectId: string, assignee: string, sprint: string) {
  const ws = useWorkspaceId();
  return useInfiniteQuery({
    queryKey: ["task-items", ws, projectId, assignee, sprint],
    queryFn: ({ pageParam }) => api.tasks.listTaskItems({
      workspaceId: ws, projectId, assigneePersonId: assignee, afterId: pageParam, limit: PAGE, backlog: sprint === BACKLOG, sprintId: sprint === BACKLOG ? "" : sprint,
    }),
    initialPageParam: "",
    getNextPageParam: (last) => (last.items.length < PAGE ? undefined : last.items.at(-1)?.id),
    enabled: !!ws && !!sprint,
  });
}

type FilterProps = {
  compact?: boolean; search: string; onSearch: (v: string) => void; projectId: string; onProject: (v: string) => void; assignee: string; onAssignee: (v: string) => void;
};

function Filters({ compact, search, onSearch, projectId, onProject, assignee, onAssignee }: FilterProps) {
  const projects = useProjects();
  const { people, name } = usePeople();
  return (
    <div className={cx("mb-3 grid grid-cols-2 gap-2", !compact && "lg:grid-cols-4")}>
      <input className="input col-span-2" placeholder={t("Tìm theo key, tiêu đề, trạng thái")} value={search} onChange={(e) => onSearch(e.target.value)} />
      <select className="input" value={projectId} onChange={(e) => onProject(e.target.value)} aria-label={t("Dự án")}>
        <option value="">{t("Mọi dự án")}</option>
        {projects.map((p) => <option key={p.id} value={p.id}>{p.key} · {p.name}</option>)}
      </select>
      <select className="input" value={assignee} onChange={(e) => onAssignee(e.target.value)} aria-label={t("Người làm")}>
        <option value="">{t("Mọi người")}</option>
        {people.map((p) => <option key={p.id} value={p.id}>{name(p.id)}</option>)}
      </select>
    </div>
  );
}

function NewTask({ projectId, sprintId }: { projectId: string; sprintId: string }) {
  const ws = useWorkspaceId();
  const [title, setTitle] = useState("");
  const queries = useQueryClient();
  const navigate = useNavigate();
  const create = useMutation({
    mutationFn: () => api.tasks.createTaskItem({ workspaceId: ws, title: title.trim(), projectId, sprintId, statusCategory: "todo" }),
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
