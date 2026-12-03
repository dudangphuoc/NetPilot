import { useEffect, useState } from "react";
import { useNavigate } from "@tanstack/react-router";
import { MoreHorizontal } from "lucide-react";
import { useMutation } from "@tanstack/react-query";
import { api, errorMessage, errorReason, type ProjectItemGroup, type ProjectView, type TaskItem } from "@copilot/client";
import { Empty, ErrorBox, Skeleton, t, useWorkspaceId } from "@copilot/ui";
import { useProject } from "./ProjectScope";
import { isProjectAdmin } from "./features";
import { readStored, useFields, useInvalidateItems, usePeople, useSetFieldValue, useViewItems, useViews, viewKey, writeStored, type FieldInput } from "./taskData";
import { iterationField, iterationsOf, usePatchItem, useSprints, type ItemPatch } from "./SprintData";
import { SprintBar } from "./SprintBar";
import { ViewTabs } from "./ViewTabs";
import { ViewFilterBar } from "./ViewFilterBar";
import { ViewTable } from "./ViewTable";
import { ViewBoard } from "./ViewBoard";
import { RoadmapView } from "./RoadmapView";
import { JiraMenuItems, JiraSheet, type JiraSheetKind } from "./JiraImport";
import { useProjectCan } from "./projectCan";

export function useCurrentView(viewId?: string) {
  const project = useProject();
  const { views, loading, error } = useViews(project.id);
  const stored = readStored(viewKey(project.id));
  const view = views.find((v) => v.id === viewId) ?? views.find((v) => v.id === stored) ?? views[0];
  useEffect(() => { if (view && viewId === view.id) writeStored(viewKey(project.id), view.id); }, [project.id, view, viewId]);
  return { views, view, loading, error };
}

export function TaskList({ viewId, activeId }: { viewId?: string; activeId?: string }) {
  const project = useProject();
  const can = useProjectCan();
  const admin = isProjectAdmin(project.myRole);
  const { views, view, loading, error } = useCurrentView(viewId);
  return (
    <div className="flex min-h-0 flex-1 flex-col p-3">
      <div className="flex items-start gap-2">
        <div className="min-w-0 flex-1"><ViewTabs projectId={project.id} views={views} current={view?.id ?? ""} admin={admin} /></div>
        {can("tasks.admin") && <ViewMoreMenu />}
      </div>
      <ErrorBox error={error ? errorMessage(error) : null} />
      {loading ? <Skeleton rows={6} /> : !view ? <Empty>{admin ? t("Project chưa có view. Tạo view mới ở trên.") : t("Project chưa có view.")}</Empty> : (
        <ViewBody key={view.id} view={view} admin={admin} canWrite={can("tasks.write")} activeId={activeId} />
      )}
    </div>
  );
}

function ViewMoreMenu() {
  const [open, setOpen] = useState(false);
  const [sheet, setSheet] = useState<JiraSheetKind | null>(null);
  return (
    <div className="relative shrink-0">
      <button className="btn-ghost px-2 py-1.5" aria-label={t("Thêm thao tác")} title={t("Thêm thao tác")} onClick={() => setOpen((o) => !o)}><MoreHorizontal size={16} /></button>
      {open && (
        <div className="absolute right-0 top-full z-20 mt-1 w-56 space-y-1 rounded-md border border-line bg-overlay p-1 shadow-lg">
          <JiraMenuItems onPick={(kind) => { setOpen(false); setSheet(kind); }} />
        </div>
      )}
      {sheet && <JiraSheet kind={sheet} onClose={() => setSheet(null)} />}
    </div>
  );
}

function ViewBody({ view, admin, canWrite, activeId }: { view: ProjectView; admin: boolean; canWrite: boolean; activeId?: string }) {
  const project = useProject();
  const [search, setSearch] = useState("");
  const { fields, error: fieldError } = useFields(project.id);
  const { sprints } = useSprints(project.id);
  const { name } = usePeople();
  const { query, groups } = useViewItems(project.id, view.id);
  const set = useSetFieldValue(project.id);
  const patch = usePatchItem();
  const iteration = iterationField(fields);
  const shown = filterGroups(groups, search);
  const onSet = (item: TaskItem, fieldId: string, value: FieldInput) => set.mutate({ itemId: item.id, fieldId, value });
  const onPatch = (item: TaskItem, p: ItemPatch) => patch.mutate({ item, patch: p });
  const writeError = set.error ?? patch.error;
  const common = { projectId: project.id, view, groups: shown, fields, activeId, canWrite, name, onSet };
  return (
    <div className="flex min-h-0 flex-1 flex-col">
      <ViewFilterBar projectId={project.id} view={view} fields={fields} admin={admin} search={search} onSearch={setSearch} />
      {iteration && <SprintBar projectId={project.id} field={iteration} iterations={iterationsOf(sprints, iteration)} />}
      {canWrite && <NewTask />}
      <ErrorBox error={query.error ? errorMessage(query.error) : fieldError ? errorMessage(fieldError) : null} />
      <ErrorBox error={writeError && errorReason(writeError) === "CONCURRENCY_CONFLICT" ? t("Task vừa được sửa ở nơi khác; bảng đã tải lại, thử lại.") : writeError ? errorMessage(writeError) : null} />
      {query.isLoading ? <Skeleton rows={6} /> : view.layout === "board" ? <ViewBoard {...common} onPatch={onPatch} />
        : view.layout === "roadmap" ? <RoadmapView {...common} /> : <ViewTable {...common} sprints={sprints} />}
      {query.hasNextPage && <button className="btn-ghost mt-2 w-full" disabled={query.isFetchingNextPage} onClick={() => void query.fetchNextPage()}>{t("Tải thêm")}</button>}
    </div>
  );
}

function filterGroups(groups: ProjectItemGroup[], search: string): ProjectItemGroup[] {
  const needle = search.trim().toLowerCase();
  if (!needle) return groups;
  return groups.map((g) => ({ ...g, items: g.items.filter((v) => v.item && `${v.item.key} ${v.item.title}`.toLowerCase().includes(needle)) }));
}

function NewTask() {
  const ws = useWorkspaceId();
  const project = useProject();
  const [title, setTitle] = useState("");
  const invalidate = useInvalidateItems();
  const navigate = useNavigate();
  const create = useMutation({
    mutationFn: () => api.tasks.createTaskItem({ workspaceId: ws, title: title.trim(), projectId: project.id }),
    onSuccess: (r) => {
      setTitle("");
      invalidate();
      if (r.item) void navigate({ to: "/p/$projectId/i/$itemId", params: { projectId: project.id, itemId: r.item.id } });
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
