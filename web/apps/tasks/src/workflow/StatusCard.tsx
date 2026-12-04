import { useState } from "react";
import { ChevronLeft, ChevronRight, GripVertical, Trash2, X, Zap } from "lucide-react";
import { cx, t } from "@copilot/ui";
import { categories, categoryLabels, triggers, type RuleDraft, type StatusDraft } from "./workflowModel";

type Props = {
  status: StatusDraft; first: boolean; last: boolean; rules: RuleDraft[]; usedTriggers: Set<string>; nextNames: string[] | null;
  onChange: (patch: Partial<StatusDraft>) => void; onRemove: () => void; onShift: (by: -1 | 1) => void; onDropBefore: (key: string) => void;
  onAddRule: (trigger: string) => void; onRemoveRule: (trigger: string) => void;
};

const label = (key: string) => triggers.find((x) => x.key === key)?.label ?? key;

export function StatusCard(p: Props) {
  const [over, setOver] = useState(false);
  const s = p.status;
  return (
    <div draggable onDragStart={(e) => { e.dataTransfer.setData("text/x-workflow-status", s.key); e.dataTransfer.effectAllowed = "move"; }}
      onDragOver={(e) => { e.preventDefault(); setOver(true); }} onDragLeave={() => setOver(false)}
      onDrop={(e) => { e.preventDefault(); setOver(false); p.onDropBefore(e.dataTransfer.getData("text/x-workflow-status")); }}
      className={cx("flex w-60 shrink-0 flex-col gap-2 rounded-md border bg-surface-2 p-2 text-sm", over ? "border-accent" : "border-line")}
      style={{ borderTopColor: s.color, borderTopWidth: 3 }}>
      <div className="flex items-center gap-1">
        <GripVertical size={14} className="shrink-0 cursor-grab text-fg-subtle" aria-hidden />
        <input type="color" className="h-6 w-6 shrink-0 rounded border border-line" value={s.color} onChange={(e) => p.onChange({ color: e.target.value })} aria-label={t("Màu")} />
        <input className="input h-7 min-w-0 flex-1 px-2 py-0" value={s.name} onChange={(e) => p.onChange({ name: e.target.value })} aria-label={t("Tên trạng thái")} />
        <button className="btn-ghost px-1 text-danger" onClick={p.onRemove} aria-label={t("Xoá trạng thái")} title={t("Xoá trạng thái")}><Trash2 size={14} /></button>
      </div>
      <div className="flex items-center gap-1">
        <select className="input h-7 min-w-0 flex-1 px-2 py-0 text-xs" value={s.category} onChange={(e) => p.onChange({ category: e.target.value as StatusDraft["category"] })} aria-label={t("Nhóm")}>
          {categories.map((c) => <option key={c} value={c}>{t(categoryLabels[c])}</option>)}
        </select>
        <span className="shrink-0 text-xs text-fg-subtle" title={t("Số task")}>{s.count}</span>
        <button className="btn-ghost px-1" disabled={p.first} onClick={() => p.onShift(-1)} aria-label={t("Dời sang trái")}><ChevronLeft size={14} /></button>
        <button className="btn-ghost px-1" disabled={p.last} onClick={() => p.onShift(1)} aria-label={t("Dời sang phải")}><ChevronRight size={14} /></button>
      </div>
      {p.nextNames && <NextSteps names={p.nextNames} />}
      <CardRules rules={p.rules} used={p.usedTriggers} onAdd={p.onAddRule} onRemove={p.onRemoveRule} />
    </div>
  );
}

function NextSteps({ names }: { names: string[] }) {
  return (
    <div className="flex flex-wrap items-center gap-1 text-xs">
      <ChevronRight size={12} className="text-fg-subtle" aria-label={t("Đi tới")} />
      {names.length === 0 ? <span className="text-fg-subtle">{t("Không đi tiếp")}</span>
        : names.map((n) => <span key={n} className="rounded bg-surface px-1.5 py-0.5">{n}</span>)}
    </div>
  );
}

function CardRules({ rules, used, onAdd, onRemove }: { rules: RuleDraft[]; used: Set<string>; onAdd: (trigger: string) => void; onRemove: (trigger: string) => void }) {
  const free = triggers.filter((x) => !used.has(x.key));
  return (
    <div className="space-y-1 border-t border-line pt-2">
      {rules.map((r) => (
        <div key={r.trigger} className="flex items-center gap-1 text-xs">
          <Zap size={12} className="shrink-0 text-warning" aria-hidden />
          <span className="min-w-0 flex-1 truncate" title={t(label(r.trigger))}>{t("Khi")} {t(label(r.trigger))}</span>
          <button className="btn-ghost px-1" onClick={() => onRemove(r.trigger)} aria-label={t("Xoá quy tắc")}><X size={12} /></button>
        </div>
      ))}
      {free.length > 0 && (
        <select className="input h-7 w-full px-2 py-0 text-xs" value="" onChange={(e) => e.target.value && onAdd(e.target.value)} aria-label={t("Thêm quy tắc")}>
          <option value="">{t("+ Tự chuyển vào đây khi…")}</option>
          {free.map((x) => <option key={x.key} value={x.key}>{t(x.label)}</option>)}
        </select>
      )}
    </div>
  );
}
