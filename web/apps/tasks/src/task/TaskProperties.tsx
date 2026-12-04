import { useState } from "react";
import { timestampDate, timestampFromDate } from "@bufbuild/protobuf/wkt";
import { X } from "lucide-react";
import type { ProjectField, TaskItem } from "@copilot/client";
import { Card, cx, t } from "@copilot/ui";
import { iterationField, iterationsOf, sprintStateLabel, useSprints } from "../SprintData";
import { usePeople, useFields } from "../taskData";
import { TaskFieldRows, ParentRow } from "../TaskFields";
import { useUpdateItem, type ItemChange } from "./useUpdateItem";
import { CONTROL, PROPERTY_GRID, PropertyRow, VALUE_TEXT } from "./PropertyRow";
import { TimeRow } from "./TimeRow";
import { TaskPropertiesView } from "./TaskPropertiesView";
import { useProjectCan } from "../projectCan";

function isPriority(f: ProjectField): boolean {
  return f.kind === "single_select" && f.name.trim().toLowerCase() === "priority";
}

function skipBuiltin(f: ProjectField): boolean {
  return f.kind === "status" || f.kind === "iteration" || isPriority(f);
}

export function TaskProperties({ item, projectId, bare }: { item: TaskItem; projectId: string; bare?: boolean }) {
  const can = useProjectCan();
  if (!can("tasks.write")) return <TaskPropertiesView item={item} projectId={projectId} skip={skipBuiltin} bare={bare} />;
  return <TaskPropertiesEdit item={item} projectId={projectId} bare={bare} />;
}

function TaskPropertiesEdit({ item, projectId, bare }: { item: TaskItem; projectId: string; bare?: boolean }) {
  const { fields } = useFields(projectId);
  const status = fields.find((f) => f.kind === "status");
  const priority = fields.find(isPriority);
  const shared = { item, disabled: false };
  const grid = (
      <div data-pc="props" className={PROPERTY_GRID}>
        <StatusRow {...shared} field={status} />
        <AssigneeRow {...shared} />
        <IterationRow {...shared} projectId={projectId} field={iterationField(fields)} />
        <PriorityRow {...shared} field={priority} />
        <DueRow {...shared} />
        <NumberRow {...shared} label={t("Ước lượng (giờ)")} value={item.estimateSeconds !== undefined ? item.estimateSeconds / 3600 : undefined}
          toChange={(v) => (v === undefined ? { clearFields: ["estimate_seconds"] } : { estimateSeconds: Math.round(v * 3600) })} />
        <NumberRow {...shared} label={t("Story point")} value={item.storyPoints}
          toChange={(v) => (v === undefined ? { clearFields: ["story_points"] } : { storyPoints: v })} />
        <TimeRow itemId={item.id} canWrite />
        <LabelsRow {...shared} />
        <TaskFieldRows item={item} projectId={projectId} canWrite skip={skipBuiltin} />
        <ParentRow item={item} projectId={projectId} canWrite />
      </div>
  );
  return bare ? grid : <Card title={t("Thuộc tính")}>{grid}</Card>;
}

type RowProps = { item: TaskItem; disabled: boolean };

function StatusRow({ item, disabled, field }: RowProps & { field?: ProjectField }) {
  const update = useUpdateItem(item);
  const options = field?.options ?? [];
  const current = options.find((o) => o.name.toLowerCase() === item.status.toLowerCase());
  return (
    <PropertyRow label={t("Trạng thái")} error={update.error}>
      {options.length > 0 ? (
        <select className={CONTROL} value={current?.id ?? ""} disabled={disabled || update.pending} aria-label={t("Trạng thái")}
          onChange={(e) => {
            const o = options.find((x) => x.id === e.target.value);
            if (o) update.save(o.category ? { status: o.name, statusCategory: o.category } : { status: o.name });
          }}>
          {!current && <option value="">{item.status || "—"}</option>}
          {options.map((o) => <option key={o.id} value={o.id}>{o.name}</option>)}
        </select>
      ) : (
        <TextControl key={item.version} value={item.status} disabled={disabled || update.pending} label={t("Trạng thái")}
          onCommit={(v) => { if (v) update.save({ status: v }); }} />
      )}
    </PropertyRow>
  );
}

function AssigneeRow({ item, disabled }: RowProps) {
  const update = useUpdateItem(item);
  const { people, name } = usePeople();
  return (
    <PropertyRow label={t("Người làm")} error={update.error}>
      <select className={CONTROL} value={item.assigneePersonId} disabled={disabled || update.pending} aria-label={t("Người làm")}
        onChange={(e) => update.save(e.target.value ? { assigneePersonId: e.target.value } : { clearFields: ["assignee_person_id"] })}>
        <option value="">—</option>
        {item.assigneePersonId && !people.some((p) => p.id === item.assigneePersonId) && <option value={item.assigneePersonId}>{name(item.assigneePersonId)}</option>}
        {people.map((p) => <option key={p.id} value={p.id}>{name(p.id)}</option>)}
      </select>
    </PropertyRow>
  );
}

function IterationRow({ item, disabled, projectId, field }: RowProps & { projectId: string; field?: ProjectField }) {
  const update = useUpdateItem(item);
  const { sprints } = useSprints(projectId);
  const shown = iterationsOf(sprints, field).filter((s) => s.id === item.sprintId || (s.state !== "closed" && (!s.projectId || s.projectId === projectId)));
  return (
    <PropertyRow label={field?.name ?? t("Iteration")} error={update.error}>
      <select className={CONTROL} value={item.sprintId} disabled={disabled || update.pending} aria-label={field?.name ?? t("Iteration")}
        onChange={(e) => update.save(e.target.value ? { sprintId: e.target.value } : { clearFields: ["sprint_id"] })}>
        <option value="">{t("Backlog")}</option>
        {shown.map((s) => <option key={s.id} value={s.id}>{s.name} · {sprintStateLabel(s.state)}</option>)}
      </select>
    </PropertyRow>
  );
}

function PriorityRow({ item, disabled, field }: RowProps & { field?: ProjectField }) {
  const update = useUpdateItem(item);
  const save = (v: string) => { if (v !== item.priority) update.save(v ? { priority: v } : { clearFields: ["priority"] }); };
  const options = field?.options ?? [];
  return (
    <PropertyRow label={t("Độ ưu tiên")} error={update.error}>
      {options.length > 0 ? (
        <select className={CONTROL} value={item.priority} disabled={disabled || update.pending} aria-label={t("Độ ưu tiên")} onChange={(e) => save(e.target.value)}>
          <option value="">—</option>
          {item.priority && !options.some((o) => o.name === item.priority) && <option value={item.priority}>{item.priority}</option>}
          {options.map((o) => <option key={o.id} value={o.name}>{o.name}</option>)}
        </select>
      ) : (
        <TextControl key={item.version} value={item.priority} disabled={disabled || update.pending} label={t("Độ ưu tiên")} onCommit={save} />
      )}
    </PropertyRow>
  );
}

function DueRow({ item, disabled }: RowProps) {
  const update = useUpdateItem(item);
  const value = item.dueAt ? timestampDate(item.dueAt).toISOString().slice(0, 10) : "";
  return (
    <PropertyRow label={t("Hạn")} error={update.error}>
      <input className={CONTROL} type="date" value={value} disabled={disabled || update.pending} aria-label={t("Hạn")}
        onChange={(e) => update.save(e.target.value ? { dueAt: timestampFromDate(new Date(`${e.target.value}T00:00:00Z`)) } : { clearFields: ["due_at"] })} />
    </PropertyRow>
  );
}

function NumberRow({ item, disabled, label, value, toChange }: RowProps & { label: string; value?: number; toChange: (v: number | undefined) => ItemChange }) {
  const update = useUpdateItem(item);
  const initial = value !== undefined ? String(Math.round(value * 100) / 100) : "";
  const [draft, setDraft] = useState(initial);
  const [seen, setSeen] = useState(initial);
  if (seen !== initial) { setSeen(initial); setDraft(initial); }
  const commit = () => {
    const v = draft.trim();
    if (v === initial) return;
    if (v && (Number.isNaN(Number(v)) || Number(v) < 0)) { setDraft(initial); return; }
    update.save(toChange(v ? Number(v) : undefined));
  };
  return (
    <PropertyRow label={label} error={update.error}>
      <input className={CONTROL} type="number" min="0" step="any" value={draft} disabled={disabled || update.pending} aria-label={label}
        onChange={(e) => setDraft(e.target.value)} onBlur={commit}
        onKeyDown={(e) => { if (e.key === "Enter") e.currentTarget.blur(); if (e.key === "Escape") setDraft(initial); }} />
    </PropertyRow>
  );
}

function LabelsRow({ item, disabled }: RowProps) {
  const update = useUpdateItem(item);
  const [draft, setDraft] = useState("");
  const set = (labels: string[]) => update.save({ labels: { values: labels } });
  const add = () => {
    const v = draft.trim();
    setDraft("");
    if (v && !item.labels.includes(v)) set([...item.labels, v]);
  };
  return (
    <PropertyRow label={t("Nhãn")} error={update.error}>
      <div className="flex min-h-8 flex-wrap items-center gap-1">
        {item.labels.map((l) => (
          <span key={l} className="badge inline-flex h-6 items-center gap-1 bg-surface-2 text-fg">
            {l}
            {!disabled && <button type="button" className="text-fg-muted hover:text-fg" aria-label={t("Bỏ nhãn {l}", { l })} disabled={update.pending}
              onClick={() => set(item.labels.filter((x) => x !== l))}><X size={10} /></button>}
          </span>
        ))}
        {!disabled && (
          <input className={cx(CONTROL, "w-auto min-w-20 flex-1")}value={draft} placeholder={t("Thêm nhãn…")} aria-label={t("Thêm nhãn")} disabled={update.pending}
            onChange={(e) => setDraft(e.target.value)} onKeyDown={(e) => { if (e.key === "Enter") { e.preventDefault(); add(); } }} />
        )}
        {disabled && item.labels.length === 0 && <span data-pc="text" className={cx(VALUE_TEXT, "text-fg-subtle")}>—</span>}
      </div>
    </PropertyRow>
  );
}

function TextControl({ value, disabled, label, onCommit }: { value: string; disabled: boolean; label: string; onCommit: (v: string) => void }) {
  const [draft, setDraft] = useState(value);
  return (
    <input className={CONTROL} value={draft} disabled={disabled} aria-label={label} onChange={(e) => setDraft(e.target.value)}
      onBlur={() => { const v = draft.trim(); if (v !== value) onCommit(v); }}
      onKeyDown={(e) => { if (e.key === "Enter") e.currentTarget.blur(); if (e.key === "Escape") setDraft(value); }} />
  );
}
