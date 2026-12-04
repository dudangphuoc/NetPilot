import { useState } from "react";
import { GripVertical } from "lucide-react";
import { Card, cx, Field, languages, t, type Lang } from "@copilot/ui";
import { allColumns, columnLabels, sectionLabels, type GroupBy, type ReportConfig, type Unit } from "./sprintTypes";

type Known = { labels: string[]; assignees: string[]; types: string[] };

export function SprintOptions({ config, onChange, known, disabled }: { config: ReportConfig; onChange: (c: ReportConfig) => void; known: Known; disabled?: boolean }) {
  const set = (patch: Partial<ReportConfig>) => onChange({ ...config, ...patch });
  return (
    <div className="flex min-w-0 flex-col gap-4">
      <Card title={t("Nội dung")}>
        <div className="flex flex-col gap-3">
          <Field label={t("Tiêu đề báo cáo")}>
            <input className="input" value={config.title} disabled={disabled} placeholder={t("Để trống: Báo cáo + tên sprint")} onChange={(e) => set({ title: e.target.value })} />
          </Field>
          <Field label={t("Chữ logo")}>
            <input className="input" value={config.logoText} disabled={disabled} maxLength={24} onChange={(e) => set({ logoText: e.target.value })} />
          </Field>
          <div className="grid grid-cols-[repeat(auto-fill,minmax(10rem,1fr))] gap-3">
            <Field label={t("Ngôn ngữ")}>
              <select className="input" value={config.language} disabled={disabled} onChange={(e) => set({ language: e.target.value as Lang })}>
                {languages.map((l) => <option key={l.code} value={l.code}>{l.label}</option>)}
              </select>
            </Field>
            <Field label={t("Nhóm theo")}>
              <select className="input" value={config.groupBy} disabled={disabled} onChange={(e) => set({ groupBy: e.target.value as GroupBy })}>
                <option value="none">{t("Không nhóm")}</option><option value="status">{t("Trạng thái")}</option>
                <option value="assignee">{t("Người làm")}</option><option value="label">{t("Nhãn")}</option>
              </select>
            </Field>
            <Field label={t("Đơn vị")}>
              <select className="input" value={config.unit} disabled={disabled} onChange={(e) => set({ unit: e.target.value as Unit })}>
                <option value="points">{t("Story point")}</option><option value="hours">{t("Giờ")}</option>
              </select>
            </Field>
          </div>
        </div>
      </Card>
      <SectionList config={config} onChange={onChange} disabled={disabled} />
      <Card title={t("Cột bảng task")}>
        <Chips all={allColumns} chosen={config.columns} label={(c) => t(columnLabels[c])} disabled={disabled}
          onChange={(xs) => set({ columns: allColumns.filter((c) => xs.includes(c)) })} />
      </Card>
      <Card title={t("Bộ lọc")}>
        <div className="flex flex-col gap-3">
          <Field label={t("Nhãn")}><Chips all={known.labels} chosen={config.labels} label={(x) => x} disabled={disabled} onChange={(labels) => set({ labels })} /></Field>
          <Field label={t("Người làm")}><Chips all={known.assignees} chosen={config.assignees} label={(x) => x} disabled={disabled} onChange={(assignees) => set({ assignees })} /></Field>
          <Field label={t("Loại task")}><Chips all={known.types} chosen={config.types} label={(x) => x} disabled={disabled} onChange={(types) => set({ types })} /></Field>
        </div>
      </Card>
    </div>
  );
}

function SectionList({ config, onChange, disabled }: { config: ReportConfig; onChange: (c: ReportConfig) => void; disabled?: boolean }) {
  const [dragging, setDragging] = useState(-1);
  const move = (from: number, to: number) => {
    if (from < 0 || from === to) return;
    const next = [...config.sections];
    const [s] = next.splice(from, 1);
    next.splice(to, 0, s);
    onChange({ ...config, sections: next });
  };
  const toggle = (i: number) => onChange({ ...config, sections: config.sections.map((s, j) => (j === i ? { ...s, on: !s.on } : s)) });
  return (
    <Card title={t("Phần của báo cáo")}>
      <ol className="flex flex-col gap-1">
        {config.sections.map((s, i) => (
          <li key={s.id} draggable={!disabled} onDragStart={() => setDragging(i)} onDragEnd={() => setDragging(-1)}
            onDragOver={(e) => e.preventDefault()} onDrop={() => { move(dragging, i); setDragging(-1); }}
            className={cx("flex items-center gap-2 rounded-md border border-line px-2 py-1.5 text-sm hover:bg-surface-2", dragging === i && "opacity-50")}>
            {!disabled && <GripVertical size={14} className="shrink-0 cursor-grab text-fg-subtle" />}
            <label className="flex min-w-0 flex-1 items-center gap-2">
              <input type="checkbox" checked={s.on} disabled={disabled} onChange={() => toggle(i)} />
              <span className={cx("truncate", !s.on && "text-fg-subtle")}>{t(sectionLabels[s.id])}</span>
            </label>
          </li>
        ))}
      </ol>
    </Card>
  );
}

function Chips<T extends string>({ all, chosen, label, onChange, disabled }: {
  all: T[]; chosen: T[]; label: (x: T) => string; onChange: (xs: T[]) => void; disabled?: boolean;
}) {
  if (all.length === 0) return <span className="text-xs text-fg-subtle">{t("Không có giá trị")}</span>;
  return (
    <div className="flex flex-wrap gap-1.5">
      {all.map((x) => {
        const on = chosen.includes(x);
        return (
          <button key={x} type="button" disabled={disabled} aria-pressed={on}
            className={cx("rounded-full border px-2.5 py-0.5 text-xs", on ? "border-accent bg-accent/10 text-fg" : "border-line text-fg-muted hover:bg-surface-2")}
            onClick={() => onChange(on ? chosen.filter((y) => y !== x) : [...chosen, x])}>{label(x)}</button>
        );
      })}
    </div>
  );
}
