import { useState } from "react";
import { useMutation, useQueryClient } from "@tanstack/react-query";
import { timestampDate, timestampFromDate } from "@bufbuild/protobuf/wkt";
import { api, errorMessage, errorReason, type TaskItem, type UpdateTaskItemRequest } from "@copilot/client";
import { Card, ErrorBox, Field, t, useWorkspaceId } from "@copilot/ui";
import { CATEGORIES, categoryLabel, usePeople, useProjects } from "./taskData";
import { SprintSelect } from "./SprintSelect";
import { useProjectCan } from "./projectCan";

type Draft = { title: string; description: string; status: string; statusCategory: string; projectId: string; assigneePersonId: string; priority: string; due: string; hours: string; points: string; labels: string; sprintId: string };
type Patch = Omit<Partial<UpdateTaskItemRequest>, "$typeName" | "labels" | "dueAt"> & { labels?: { values: string[] }; dueAt?: ReturnType<typeof timestampFromDate>; clearFields: string[] };

function draftOf(i: TaskItem): Draft {
  return {
    title: i.title, description: i.description, status: i.status, statusCategory: i.statusCategory, projectId: i.projectId, assigneePersonId: i.assigneePersonId,
    priority: i.priority, due: i.dueAt ? timestampDate(i.dueAt).toISOString().slice(0, 10) : "",
    hours: i.estimateSeconds !== undefined ? String(i.estimateSeconds / 3600) : "", points: i.storyPoints !== undefined ? String(i.storyPoints) : "", labels: i.labels.join(", "),
    sprintId: i.sprintId,
  };
}

function patchOf(before: Draft, after: Draft): Patch {
  const p: Patch = { clearFields: [] };
  const text = (k: "title" | "description" | "status" | "statusCategory") => { if (after[k] !== before[k]) p[k] = after[k]; };
  text("title"); text("description"); text("status"); text("statusCategory");
  const nullable = (k: "projectId" | "assigneePersonId" | "priority" | "sprintId", field: string) => {
    if (after[k] === before[k]) return;
    if (after[k].trim()) p[k] = after[k].trim(); else p.clearFields.push(field);
  };
  nullable("projectId", "project_id"); nullable("assigneePersonId", "assignee_person_id"); nullable("priority", "priority");
  nullable("sprintId", "sprint_id");
  if (after.due !== before.due) { if (after.due) p.dueAt = timestampFromDate(new Date(`${after.due}T00:00:00Z`)); else p.clearFields.push("due_at"); }
  if (after.hours !== before.hours) { if (after.hours.trim()) p.estimateSeconds = Math.round(Number(after.hours) * 3600); else p.clearFields.push("estimate_seconds"); }
  if (after.points !== before.points) { if (after.points.trim()) p.storyPoints = Number(after.points); else p.clearFields.push("story_points"); }
  if (after.labels !== before.labels) p.labels = { values: after.labels.split(",").map((l) => l.trim()).filter(Boolean) };
  return p;
}

export function TaskForm({ item, onReload }: { item: TaskItem; onReload: () => void }) {
  const ws = useWorkspaceId();
  const can = useProjectCan();
  const queries = useQueryClient();
  const [before] = useState(() => draftOf(item));
  const [draft, setDraft] = useState(before);
  const patch = patchOf(before, draft);
  const dirty = Object.keys(patch).length > 1 || patch.clearFields.length > 0;
  const save = useMutation({
    mutationFn: () => api.tasks.updateTaskItem({ workspaceId: ws, id: item.id, expectedVersion: item.version, ...patch }),
    onSuccess: (r) => {
      if (r.item) queries.setQueryData(["task-item", ws, item.id], { ...r, item: r.item });
      void queries.invalidateQueries({ queryKey: ["task-items", ws] });
    },
  });
  const conflict = save.error && errorReason(save.error) === "CONCURRENCY_CONFLICT";
  const set = (k: keyof Draft) => (e: { target: { value: string } }) => setDraft((d) => ({ ...d, [k]: e.target.value }));
  return (
    <Card title={t("Thông tin")}>
      {conflict ? (
        <div className="mb-3 flex items-center justify-between gap-2 rounded-md border border-line bg-surface-2 px-3 py-2 text-sm">
          <span>{t("Task vừa được sửa ở nơi khác. Tải lại để xem bản mới rồi sửa lại.")}</span>
          <button className="btn-ghost" onClick={onReload}>{t("Tải lại")}</button>
        </div>
      ) : <ErrorBox error={save.error ? errorMessage(save.error) : null} />}
      <fieldset disabled={!can("tasks.write") || save.isPending} className="grid gap-3 sm:grid-cols-2">
        <div className="sm:col-span-2"><Field label={t("Tiêu đề")}><input className="input" value={draft.title} onChange={set("title")} /></Field></div>
        <div className="sm:col-span-2"><Field label={t("Mô tả")}><textarea className="input min-h-32" value={draft.description} onChange={set("description")} /></Field></div>
        <Field label={t("Trạng thái")}><input className="input" value={draft.status} onChange={set("status")} /></Field>
        <Field label={t("Nhóm trạng thái")}>
          <select className="input" value={draft.statusCategory} onChange={set("statusCategory")}>{CATEGORIES.map((c) => <option key={c} value={c}>{categoryLabel(c)}</option>)}</select>
        </Field>
        <ProjectSelect value={draft.projectId} onChange={set("projectId")} />
        <PersonSelect value={draft.assigneePersonId} onChange={set("assigneePersonId")} />
        <SprintSelect value={draft.sprintId} projectId={draft.projectId} onChange={set("sprintId")} />
        <Field label={t("Độ ưu tiên")}><input className="input" value={draft.priority} onChange={set("priority")} /></Field>
        <Field label={t("Hạn")}><input className="input" type="date" value={draft.due} onChange={set("due")} /></Field>
        <Field label={t("Ước lượng (giờ)")}><input className="input" type="number" min="0" step="any" value={draft.hours} onChange={set("hours")} /></Field>
        <Field label={t("Story point")}><input className="input" type="number" min="0" step="any" value={draft.points} onChange={set("points")} /></Field>
        <div className="sm:col-span-2"><Field label={t("Nhãn (cách nhau bằng dấu phẩy)")}><input className="input" value={draft.labels} onChange={set("labels")} /></Field></div>
      </fieldset>
      <div className="mt-3 flex justify-end gap-2">
        <button className="btn-ghost" disabled={!dirty || save.isPending} onClick={() => { setDraft(before); save.reset(); }}>{t("Huỷ")}</button>
        {can("tasks.write") && <button className="btn-primary" disabled={!dirty || save.isPending} onClick={() => save.mutate()}>{t("Lưu")}</button>}
      </div>
    </Card>
  );
}

function ProjectSelect({ value, onChange }: { value: string; onChange: (e: { target: { value: string } }) => void }) {
  const projects = useProjects();
  return (
    <Field label={t("Dự án")}>
      <select className="input" value={value} onChange={onChange}>
        <option value="">—</option>
        {projects.map((p) => <option key={p.id} value={p.id}>{p.key} · {p.name}</option>)}
      </select>
    </Field>
  );
}

function PersonSelect({ value, onChange }: { value: string; onChange: (e: { target: { value: string } }) => void }) {
  const { people, name } = usePeople();
  return (
    <Field label={t("Người làm")}>
      <select className="input" value={value} onChange={onChange}>
        <option value="">—</option>
        {people.map((p) => <option key={p.id} value={p.id}>{name(p.id)}</option>)}
      </select>
    </Field>
  );
}
