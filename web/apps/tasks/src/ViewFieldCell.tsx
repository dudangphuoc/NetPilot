import { useState } from "react";
import type { ProjectField, TaskItem, TaskSprint } from "@copilot/client";
import { cx, t } from "@copilot/ui";
import { fieldValue, statusOption, type FieldInput } from "./taskData";

type Props = {
  item: TaskItem; field: ProjectField; sprints: TaskSprint[]; canWrite: boolean; name: (id: string) => string;
  onSet: (value: FieldInput) => void; className?: string; control?: string;
};

export function ViewFieldCell({ item, field, sprints, canWrite, name, onSet, className, control }: Props) {
  const box = control ?? cx("input w-full min-w-0 py-0.5 text-xs", className);
  if (field.kind === "status" || field.kind === "single_select" || field.kind === "iteration") {
    return <ChoiceCell item={item} field={field} sprints={sprints} disabled={!canWrite} className={box} onSet={onSet} />;
  }
  if (field.kind === "number" || field.kind === "text" || field.kind === "date") {
    return <InputCell key={`${item.id}:${item.version}`} item={item} field={field} disabled={!canWrite} className={box} onSet={onSet} />;
  }
  return <span className="text-xs text-fg-muted">{readOnlyValue(item, field, name)}</span>;
}

type ChoiceProps = { item: TaskItem; field: ProjectField; sprints: TaskSprint[]; disabled: boolean; className: string; onSet: (value: FieldInput) => void };

function ChoiceCell({ item, field, sprints, disabled, className, onSet }: ChoiceProps) {
  const choices = field.kind === "iteration"
    ? sprints.filter((s) => s.fieldId === field.id && (s.state !== "closed" || s.id === item.sprintId)).map((s) => ({ id: s.id, name: s.name }))
    : field.options.map((o) => ({ id: o.id, name: o.name }));
  const current = field.kind === "status" ? statusOption(field, item)?.id ?? "" : field.kind === "iteration" ? item.sprintId : fieldValue(item, field.id)?.optionId ?? "";
  return (
    <select className={className} value={current} disabled={disabled} aria-label={field.name}
      onClick={(e) => e.stopPropagation()} onChange={(e) => onSet({ optionId: e.target.value })}>
      {(field.kind !== "status" || !current) && <option value="">—</option>}
      {choices.map((c) => <option key={c.id} value={c.id}>{c.name}</option>)}
    </select>
  );
}

type InputProps = { item: TaskItem; field: ProjectField; disabled: boolean; className: string; onSet: (value: FieldInput) => void };

function InputCell({ item, field, disabled, className, onSet }: InputProps) {
  const stored = fieldValue(item, field.id);
  const initial = field.kind === "number" ? (stored?.numberValue !== undefined ? String(stored.numberValue) : "") : field.kind === "date" ? stored?.dateValue ?? "" : stored?.textValue ?? "";
  const [draft, setDraft] = useState(initial);
  const commit = () => {
    if (draft === initial) return;
    if (field.kind === "number" && draft.trim() && Number.isNaN(Number(draft))) { setDraft(initial); return; }
    onSet(!draft.trim() ? {} : field.kind === "number" ? { numberValue: Number(draft) } : field.kind === "date" ? { dateValue: draft } : { textValue: draft });
  };
  return (
    <input className={className} value={draft} disabled={disabled} aria-label={field.name}
      type={field.kind === "date" ? "date" : field.kind === "number" ? "number" : "text"} step="any"
      onClick={(e) => e.stopPropagation()} onChange={(e) => setDraft(e.target.value)} onBlur={commit}
      onKeyDown={(e) => { if (e.key === "Enter") (e.target as HTMLInputElement).blur(); if (e.key === "Escape") setDraft(initial); }} />
  );
}

function readOnlyValue(item: TaskItem, field: ProjectField, name: (id: string) => string): string {
  if (field.kind === "sub_issues_progress") return item.subIssues && item.subIssues.total > 0 ? `${item.subIssues.done}/${item.subIssues.total}` : "—";
  const builtin: Record<string, string> = {
    Title: item.title, Assignees: name(item.assigneePersonId), Labels: item.labels.join(", "),
    "Story points": item.storyPoints !== undefined ? String(item.storyPoints) : "", "Parent issue": item.parentId ? t("Có") : "",
  };
  return builtin[field.name] || fieldValue(item, field.id)?.textValue || "—";
}
