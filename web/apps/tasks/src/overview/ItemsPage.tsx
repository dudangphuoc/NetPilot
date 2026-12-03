import { useRef, useState } from "react";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { create } from "@bufbuild/protobuf";
import { timestampDate, timestampFromDate } from "@bufbuild/protobuf/wkt";
import { UserCheck } from "lucide-react";
import { api, errorMessage, ProjectFieldSchema, ProjectItemGroupSchema, ProjectViewSchema, TaskItemSchema, type PortfolioItem, type ProjectField, type ProjectItemGroup, type TaskItem } from "@copilot/client";
import { cx, ErrorBox, PageHeader, Skeleton, t } from "@copilot/ui";
import { ViewTable } from "../ViewTable";
import { ViewBoard } from "../ViewBoard";
import { RoadmapView } from "../RoadmapView";
import type { FieldInput } from "../taskData";
import { healthNames, usePortfolioProjects } from "./portfolio";
import { Segmented } from "./Segmented";

type Layout = "table" | "board" | "roadmap";

const control = "input h-8 w-auto py-0";

function day(value: string) {
  return value ? timestampFromDate(new Date(`${value}T00:00:00Z`)) : undefined;
}

function toItem(p: PortfolioItem): TaskItem {
  return create(TaskItemSchema, {
    id: p.id, projectId: p.projectId, key: p.key, title: p.title, status: p.status, statusCategory: p.statusCategory,
    assigneePersonId: p.assigneeUserId, dueAt: p.dueAt, updatedAt: p.updatedAt,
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
  const [projectId, setProjectId] = useState("");
  const [mine, setMine] = useState(false);
  const [person, setPerson] = useState("");
  const [status, setStatus] = useState("");
  const [health, setHealth] = useState("");
  const [dueAfter, setDueAfter] = useState("");
  const [dueBefore, setDueBefore] = useState("");
  const [layout, setLayout] = useState<Layout>("table");
  const assignee = mine ? "me" : person;
  const filter = { projectIds: projectId ? [projectId] : [], assignee, status, health, dueAfter, dueBefore };
  const list = useQuery({
    queryKey: ["portfolio-items", filter],
    queryFn: () => api.tasksPortfolio.listPortfolioItems({ ...filter, dueAfter: day(dueAfter), dueBefore: day(dueBefore) }),
  });
  const seen = useRef(new Map<string, string>());
  const raw = list.data?.items ?? [];
  for (const i of raw) if (i.assigneeUserId) seen.current.set(i.assigneeUserId, i.assigneeName || i.assigneeUserId.slice(0, 8));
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
      <div className="flex flex-wrap items-center gap-2">
        <select className={control} value={projectId} onChange={(e) => setProjectId(e.target.value)} aria-label={t("Project")}>
          <option value="">{t("Mọi project")}</option>
          {projects.map((p) => <option key={p.projectId} value={p.projectId}>{p.key} · {p.name}</option>)}
        </select>
        <button type="button" aria-pressed={mine} onClick={() => setMine(!mine)} className={cx("btn-ghost h-8", mine && "border-primary bg-surface-2")}>
          <UserCheck size={14} />{t("Việc của tôi")}
        </button>
        <select className={control} value={person} disabled={mine} onChange={(e) => setPerson(e.target.value)} aria-label={t("Người")}>
          <option value="">{t("Mọi người")}</option>
          {[...seen.current].map(([id, n]) => <option key={id} value={id}>{n}</option>)}
        </select>
        <select className={control} value={status} onChange={(e) => setStatus(e.target.value)} aria-label={t("Trạng thái")}>
          <option value="">{t("Mọi trạng thái")}</option>
          <option value="todo">{t("Cần làm")}</option>
          <option value="in_progress">{t("Đang làm")}</option>
          <option value="done">{t("Xong")}</option>
        </select>
        <select className={control} value={health} onChange={(e) => setHealth(e.target.value)} aria-label="Health">
          <option value="">{t("Mọi health")}</option>
          {healthNames.map((h) => <option key={h} value={h}>{h}</option>)}
        </select>
        <input className={control} type="date" value={dueAfter} onChange={(e) => setDueAfter(e.target.value)} aria-label={t("Hạn từ")} title={t("Hạn từ")} />
        <input className={control} type="date" value={dueBefore} onChange={(e) => setDueBefore(e.target.value)} aria-label={t("Hạn đến")} title={t("Hạn đến")} />
        <div className="ml-auto">
          <Segmented label={t("Kiểu xem")} value={layout} onChange={setLayout}
            options={[{ key: "table", label: t("Bảng") }, { key: "board", label: t("Board") }, { key: "roadmap", label: t("Roadmap") }]} />
        </div>
      </div>
      <ErrorBox error={list.error ? errorMessage(list.error) : update.error ? errorMessage(update.error) : null} />
      {list.isLoading ? <Skeleton rows={6} />
        : layout === "board" ? <ViewBoard {...common} name={name} onPatch={() => undefined} />
        : layout === "roadmap" ? <RoadmapView {...common} />
        : <ViewTable {...common} sprints={[]} name={name} />}
    </div>
  );
}
