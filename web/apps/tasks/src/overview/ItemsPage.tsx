import { useRef, useState } from "react";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { create } from "@bufbuild/protobuf";
import { timestampDate, timestampFromDate } from "@bufbuild/protobuf/wkt";
import { api, errorMessage, ProjectFieldSchema, ProjectItemGroupSchema, ProjectViewSchema, TaskItemSchema, type PortfolioItem, type ProjectField, type ProjectItemGroup, type TaskItem } from "@copilot/client";
import { ErrorBox, PageHeader, Skeleton, t } from "@copilot/ui";
import { ViewTable } from "../ViewTable";
import { ViewBoard } from "../ViewBoard";
import { RoadmapView } from "../RoadmapView";
import type { FieldInput } from "../taskData";
import { healthNames, usePortfolioProjects } from "./portfolio";
import { Segmented } from "./Segmented";
import { ListFilterBar, type FilterSection } from "../ListFilterBar";
import { useListFilter } from "../listFilter";

type Layout = "table" | "board" | "roadmap";

function day(value: string) {
  return value ? timestampFromDate(new Date(`${value}T00:00:00Z`)) : undefined;
}

function nextDay(value: string) {
  const d = new Date(`${value}T00:00:00Z`);
  d.setUTCDate(d.getUTCDate() + 1);
  return timestampFromDate(d);
}

function toItem(p: PortfolioItem): TaskItem {
  return create(TaskItemSchema, {
    id: p.id, projectId: p.projectId, key: p.key, title: p.title, status: p.status, statusCategory: p.statusCategory,
    assigneePersonId: p.assigneeUserId, dueAt: p.dueAt, updatedAt: p.updatedAt, labels: p.labels, priority: p.priority,
    fieldValues: [{ fieldId: "health", textValue: p.health }, { fieldId: "due", dateValue: p.dueAt ? timestampDate(p.dueAt).toISOString().slice(0, 10) : undefined }],
  });
}

function columns(statuses: string[]): ProjectField[] {
  return [
    create(ProjectFieldSchema, { id: "status", name: t("Trạng thái"), kind: "status", options: statuses.map((s) => ({ id: s, name: s })) }),
    create(ProjectFieldSchema, { id: "assignee", name: "Assignees", kind: "builtin" }),
    create(ProjectFieldSchema, { id: "due", name: t("Hạn"), kind: "date" }),
    create(ProjectFieldSchema, { id: "health", name: "Health", kind: "builtin" }),
  ];
}

export function ItemsPage() {
  const { projects } = usePortfolioProjects();
  const queries = useQueryClient();
  const { filter: f } = useListFilter();
  const [layout, setLayout] = useState<Layout>("table");
  const filter = {
    projectIds: f.project ? [f.project] : [], assignee: f.mine ? "me" : f.assignee.length === 1 ? f.assignee[0] : "", status: f.status.length === 1 ? f.status[0] : "",
    health: f.health, search: f.q, labels: f.label, priorities: f.priority, itemTypes: f.type, currentIteration: f.iteration.includes("current"),
  };
  const list = useQuery({
    queryKey: ["portfolio-items", filter, f.dueFrom, f.dueTo],
    queryFn: () => api.tasksPortfolio.listPortfolioItems({ ...filter, dueAfter: day(f.dueFrom), dueBefore: f.dueTo ? nextDay(f.dueTo) : undefined }),
  });
  const seen = useRef(new Map<string, string>());
  const facets = useRef({ label: new Set<string>(), priority: new Set<string>(), type: new Set<string>() });
  const raw = (list.data?.items ?? []).filter((i) => (f.mine || f.assignee.length < 2 || f.assignee.includes(i.assigneeUserId))
    && (f.status.length < 2 || f.status.includes(i.statusCategory)));
  for (const i of list.data?.items ?? []) {
    if (i.assigneeUserId) seen.current.set(i.assigneeUserId, i.assigneeName || i.assigneeUserId.slice(0, 8));
    for (const l of i.labels) facets.current.label.add(l);
    if (i.priority) facets.current.priority.add(i.priority);
    if (i.type) facets.current.type.add(i.type);
  }
  const facet = (set: Set<string>) => [...set].sort().map((x) => ({ id: x, label: x }));
  const sections: FilterSection[] = [
    { key: "status", label: t("Trạng thái"), options: [{ id: "todo", label: t("Cần làm") }, { id: "in_progress", label: t("Đang làm") }, { id: "done", label: t("Xong") }] },
    { key: "assignee", label: t("Người làm"), options: [...seen.current].map(([id, n]) => ({ id, label: n })) },
    { key: "priority", label: t("Độ ưu tiên"), options: facet(facets.current.priority) },
    { key: "label", label: t("Nhãn"), options: facet(facets.current.label) },
    { key: "iteration", label: t("Iteration"), options: [{ id: "current", label: t("Iteration hiện tại") }] },
    { key: "type", label: t("Loại"), options: facet(facets.current.type) },
  ];
  const items = raw.map(toItem);
  const writable = new Set(raw.filter((i) => i.writable).map((i) => i.id));
  const statuses = [...new Set(raw.map((i) => i.status).filter(Boolean))];
  const fields = columns(statuses);
  const name = (id: string) => (id ? seen.current.get(id) ?? id.slice(0, 8) : "");
  const workspaceOf = (pid: string) => projects.find((p) => p.projectId === pid)?.workspaceId ?? "";
  const update = useMutation({
    mutationFn: ({ item, fieldId, value }: { item: TaskItem; fieldId: string; value: FieldInput }) => api.tasks.updateTaskItem(
      fieldId === "status" ? { workspaceId: workspaceOf(item.projectId), id: item.id, status: value.optionId ?? "" }
        : value.dateValue ? { workspaceId: workspaceOf(item.projectId), id: item.id, dueAt: day(value.dateValue) }
        : { workspaceId: workspaceOf(item.projectId), id: item.id, clearFields: ["due_at"] }),
    onSettled: () => void queries.invalidateQueries({ queryKey: ["portfolio-items"] }),
  });
  const onSet = (item: TaskItem, fieldId: string, value: FieldInput) => {
    if (fieldId === "status" || fieldId === "due") update.mutate({ item, fieldId, value });
  };
  const view = create(ProjectViewSchema, { id: "portfolio", layout, config: { columnField: "status", zoom: "month" } });
  const groups: ProjectItemGroup[] = layout === "board"
    ? statuses.map((s) => create(ProjectItemGroupSchema, { key: s, name: s, items: items.filter((i) => i.status === s).map((item) => ({ item })) }))
    : [create(ProjectItemGroupSchema, { key: "", items: items.map((item) => ({ item, target: item.dueAt ? timestampDate(item.dueAt).toISOString().slice(0, 10) : "" })) })];
  const common = { projectId: "", view, groups, fields, canWrite: true, showProject: true, canWriteItem: (i: TaskItem) => writable.has(i.id), onSet };
  return (
    <div className="flex min-h-0 flex-1 flex-col gap-4 p-4">
      <PageHeader title={t("Task")}>{t("Task của mọi project bạn tham gia, tối đa 2000 dòng mới nhất.")}</PageHeader>
      <ListFilterBar sections={sections} extra={(v, set) => <>
        <label className="block space-y-2">
          <span className="text-xs font-semibold text-fg-muted">{t("Project")}</span>
          <select className="input h-8 py-0 text-xs" value={v.project} onChange={(e) => set({ project: e.target.value })}>
            <option value="">{t("Mọi project")}</option>
            {projects.map((p) => <option key={p.projectId} value={p.projectId}>{p.key} · {p.name}</option>)}
          </select>
        </label>
        <label className="block space-y-2">
          <span className="text-xs font-semibold text-fg-muted">Health</span>
          <select className="input h-8 py-0 text-xs" value={v.health} onChange={(e) => set({ health: e.target.value })}>
            <option value="">{t("Mọi health")}</option>
            {healthNames.map((h) => <option key={h} value={h}>{h}</option>)}
          </select>
        </label>
      </>}>
        <div className="flex h-8 items-center">
          <Segmented label={t("Kiểu xem")} value={layout} onChange={setLayout}
            options={[{ key: "table", label: t("Bảng") }, { key: "board", label: t("Board") }, { key: "roadmap", label: t("Roadmap") }]} />
        </div>
      </ListFilterBar>
      <ErrorBox error={list.error ? errorMessage(list.error) : update.error ? errorMessage(update.error) : null} />
      {list.isLoading ? <Skeleton rows={6} />
        : layout === "board" ? <ViewBoard {...common} name={name} onPatch={() => undefined} />
        : layout === "roadmap" ? <RoadmapView {...common} />
        : <ViewTable {...common} sprints={[]} name={name} />}
    </div>
  );
}
