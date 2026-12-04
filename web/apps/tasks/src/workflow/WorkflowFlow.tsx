import { useState } from "react";
import { ArrowRight, Plus } from "lucide-react";
import { cx, t } from "@copilot/ui";
import { StatusCard } from "./StatusCard";
import { defaultColors, moveStatus, newKey, removeStatus, type StatusDraft, type WorkflowDraft } from "./workflowModel";

export function WorkflowFlow({ draft, onChange }: { draft: WorkflowDraft; onChange: (d: WorkflowDraft) => void }) {
  const used = new Set(draft.rules.map((r) => r.trigger));
  const patch = (key: string, p: Partial<StatusDraft>) => onChange({ ...draft, statuses: draft.statuses.map((s) => (s.key === key ? { ...s, ...p } : s)) });
  const shift = (i: number, by: -1 | 1) => {
    const target = draft.statuses[i + by + (by > 0 ? 1 : 0)];
    onChange(moveStatus(draft, draft.statuses[i].key, target?.key ?? null));
  };
  const add = () => onChange({ ...draft, statuses: [...draft.statuses, { key: newKey(), id: "", name: t("Trạng thái mới"), color: defaultColors.todo, category: "todo", count: 0 }] });
  const names = (key: string) => draft.restricted
    ? draft.links.filter((l) => l.from === key).map((l) => draft.statuses.find((s) => s.key === l.to)?.name ?? "").filter(Boolean) : null;
  return (
    <div className="flex items-stretch gap-1 overflow-x-auto pb-2">
      {draft.statuses.map((s, i) => (
        <div key={s.key} className="flex items-center gap-1">
          <StatusCard status={s} first={i === 0} last={i === draft.statuses.length - 1} usedTriggers={used} nextNames={names(s.key)}
            rules={draft.rules.filter((r) => r.to === s.key)}
            onChange={(p) => patch(s.key, p)} onRemove={() => onChange(removeStatus(draft, s.key))} onShift={(by) => shift(i, by)}
            onDropBefore={(key) => key && onChange(moveStatus(draft, key, s.key))}
            onAddRule={(trigger) => onChange({ ...draft, rules: [...draft.rules, { trigger, to: s.key }] })}
            onRemoveRule={(trigger) => onChange({ ...draft, rules: draft.rules.filter((r) => r.trigger !== trigger) })} />
          {i < draft.statuses.length - 1 && <ArrowRight size={14} className="shrink-0 text-fg-subtle" aria-hidden />}
        </div>
      ))}
      <EndSlot onAdd={add} onDrop={(key) => key && onChange(moveStatus(draft, key, null))} />
    </div>
  );
}

function EndSlot({ onAdd, onDrop }: { onAdd: () => void; onDrop: (key: string) => void }) {
  const [over, setOver] = useState(false);
  return (
    <button onClick={onAdd} onDragOver={(e) => { e.preventDefault(); setOver(true); }} onDragLeave={() => setOver(false)}
      onDrop={(e) => { e.preventDefault(); setOver(false); onDrop(e.dataTransfer.getData("text/x-workflow-status")); }}
      className={cx("flex w-28 shrink-0 flex-col items-center justify-center gap-1 rounded-md border border-dashed text-xs text-fg-muted hover:text-fg",
        over ? "border-accent" : "border-line")}>
      <Plus size={16} />{t("Thêm trạng thái")}
    </button>
  );
}
