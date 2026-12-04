import { useEffect, useRef, useState } from "react";
import { useMutation } from "@tanstack/react-query";
import { api, errorMessage, errorReason, type ProjectField, type ProjectItemGroup, type ProjectView, type TaskItem, type TaskPerson, type TaskSprint } from "@copilot/client";
import { Empty, ErrorBox, Skeleton, t, useWorkspaceId } from "@copilot/ui";
import { useProject } from "./ProjectScope";
import { isProjectAdmin } from "./features";
import { readStored, useFields, useInvalidateItems, usePeople, useSetFieldValue, useViewItems, useViews, viewKey, writeStored, type FieldInput } from "./taskData";
import { iterationField, iterationsOf, usePatchItem, useSprints, type ItemPatch } from "./SprintData";
import { SprintBar } from "./SprintBar";
import { ViewFilterBar } from "./ViewFilterBar";
import type { FilterSection } from "./ListFilterBar";
import { useListFilter } from "./listFilter";
import { ViewTable } from "./ViewTable";
import { ViewBoard } from "./ViewBoard";
import { RoadmapView } from "./RoadmapView";
import { JiraButtons } from "./JiraImport";
import { useProjectCan } from "./projectCan";
import { SyncNow } from "./task/SyncNow";
import { BulkDeleteBar, useSelection } from "./BulkDeleteBar";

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
  const { view, loading, error } = useCurrentView(viewId);
  return (
    <div className="flex min-h-0 flex-1 flex-col gap-4 p-4">
      <div className="flex min-h-9 flex-wrap items-center gap-2">
        <h1 className="min-w-0 flex-1 truncate text-lg font-semibold">{view?.name ?? ""}</h1>
        {can("tasks.admin") && <SyncNow projectId={project.id} />}
        {can("tasks.admin") && <JiraButtons />}
      </div>
      <ErrorBox error={error ? errorMessage(error) : null} />
      {loading ? <Skeleton rows={6} /> : !view ? <Empty>{admin ? t("Project chưa có view. Tạo view mới ở thanh bên.") : t("Project chưa có view.")}</Empty> : (
        <ViewBody key={view.id} view={view} admin={admin} canWrite={can("tasks.write")} activeId={activeId} />
      )}
    </div>
  );
}

function ViewBody({ view, admin, canWrite, activeId }: { view: ProjectView; admin: boolean; canWrite: boolean; activeId?: string }) {
  const project = useProject();
  const { filter } = useListFilter();
  const { fields, error: fieldError } = useFields(project.id);
  const { sprints } = useSprints(project.id);
  const { people, name } = usePeople();
  const { query, groups } = useViewItems(project.id, view.id, filter);
  const set = useSetFieldValue(project.id);
  const patch = usePatchItem();
  const iteration = iterationField(fields);
  const sections = useViewSections(fields, sprints, people, groups);
  const onSet = (item: TaskItem, fieldId: string, value: FieldInput) => set.mutate({ itemId: item.id, fieldId, value });
  const onPatch = (item: TaskItem, p: ItemPatch) => patch.mutate({ item, patch: p });
  const writeError = set.error ?? patch.error;
  const selection = useSelection();
  const common = { projectId: project.id, view, groups, fields, activeId, canWrite, name, onSet };
  return (
    <div className="flex min-h-0 flex-1 flex-col gap-4">
      <ViewFilterBar projectId={project.id} view={view} fields={fields} admin={admin} sections={sections} />
      {iteration && <SprintBar projectId={project.id} field={iteration} iterations={iterationsOf(sprints, iteration)} />}
      {canWrite && <NewTask />}
      <ErrorBox error={query.error ? errorMessage(query.error) : fieldError ? errorMessage(fieldError) : null} />
      <ErrorBox error={writeError && errorReason(writeError) === "CONCURRENCY_CONFLICT" ? t("Task vừa được sửa ở nơi khác; bảng đã tải lại, thử lại.") : writeError ? errorMessage(writeError) : null} />
      {query.isLoading ? <Skeleton rows={6} /> : view.layout === "board" ? <ViewBoard {...common} onPatch={onPatch} />
        : view.layout === "roadmap" ? <RoadmapView {...common} /> : (
          <>
            {canWrite && <BulkDeleteBar projectId={project.id} selected={selection.selected} onDone={selection.clear} />}
            <ViewTable {...common} sprints={sprints} {...(canWrite ? { selected: selection.selected, onSelect: selection.onSelect } : {})} />
          </>
        )}
      {query.hasNextPage && <button className="btn-ghost w-full" disabled={query.isFetchingNextPage} onClick={() => void query.fetchNextPage()}>{t("Tải thêm")}</button>}
    </div>
  );
}

function useViewSections(fields: ProjectField[], sprints: TaskSprint[], people: TaskPerson[], groups: ProjectItemGroup[]): FilterSection[] {
  const seen = useRef(new Set<string>());
  for (const g of groups) for (const v of g.items) for (const l of v.item?.labels ?? []) seen.current.add(l);
  const named = (name: string) => fields.find((f) => f.name.toLowerCase() === name)?.options.map((o) => ({ id: o.name, label: o.name })) ?? [];
  const iteration = iterationField(fields);
  return [
    { key: "status", label: t("Trạng thái"), options: fields.find((f) => f.kind === "status")?.options.map((o) => ({ id: o.name, label: o.name })) ?? [] },
    { key: "assignee", label: t("Người làm"), options: people.map((p) => ({ id: p.id, label: p.displayName || p.email || p.id.slice(0, 8) })) },
    { key: "priority", label: t("Độ ưu tiên"), options: named("priority") },
    { key: "label", label: t("Nhãn"), options: [...seen.current].sort().map((l) => ({ id: l, label: l })) },
    { key: "iteration", label: t("Iteration"), options: iteration ? [{ id: "current", label: t("Iteration hiện tại") }, ...iterationsOf(sprints, iteration).map((s) => ({ id: s.id, label: s.name }))] : [] },
    { key: "type", label: t("Loại"), options: named("type") },
  ];
}

function NewTask() {
  const ws = useWorkspaceId();
  const project = useProject();
  const [title, setTitle] = useState("");
  const box = useRef<HTMLInputElement>(null);
  const invalidate = useInvalidateItems();
  const create = useMutation({
    mutationFn: (value: string) => api.tasks.createTaskItem({ workspaceId: ws, title: value, projectId: project.id }),
    onSuccess: () => { setTitle(""); invalidate(); },
    onSettled: () => box.current?.focus(),
  });
  return (
    <form onSubmit={(e) => { e.preventDefault(); if (title.trim() && !create.isPending) create.mutate(title.trim()); }}>
      <ErrorBox error={create.error ? errorMessage(create.error) : null} />
      <div className="flex gap-2">
        <input ref={box} className="input flex-1" placeholder={t("Task mới… (Enter để tạo)")} aria-label={t("Tiêu đề task mới")} value={title} onChange={(e) => setTitle(e.target.value)} />
        <button className="btn-primary" disabled={!title.trim() || create.isPending}>{t("Tạo")}</button>
      </div>
    </form>
  );
}
