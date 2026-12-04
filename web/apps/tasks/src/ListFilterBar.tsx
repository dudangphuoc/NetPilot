import { useEffect, useState, type ReactNode } from "react";
import { Filter, Search, UserCheck, X } from "lucide-react";
import { cx, Sheet, t } from "@copilot/ui";
import { useListFilter, type ListFilter, type ListFilterKey } from "./listFilter";

export type FilterOption = { id: string; label: string };

export type FilterSection = { key: ListFilterKey; label: string; options: FilterOption[] };

type Props = { sections: FilterSection[]; extra?: (filter: ListFilter, set: (patch: Partial<ListFilter>) => void) => ReactNode; children?: ReactNode };

export function ListFilterBar({ sections, extra, children }: Props) {
  const { filter, set, clear, count } = useListFilter();
  const [open, setOpen] = useState(false);
  const [draft, setDraft] = useState(filter.q);
  useEffect(() => setDraft(filter.q), [filter.q]);
  useEffect(() => {
    if (draft === filter.q) return;
    const timer = window.setTimeout(() => set({ q: draft.trim() }), 300);
    return () => window.clearTimeout(timer);
  }, [draft, filter.q]);
  return (
    <div className="flex min-w-0 flex-wrap items-center gap-2">
      <label className="relative w-64 min-w-0 shrink">
        <Search size={14} className="pointer-events-none absolute left-2 top-1/2 -translate-y-1/2 text-fg-subtle" />
        <input className="input h-8 w-full py-0 pl-7 text-xs" type="search" value={draft} maxLength={200} onChange={(e) => setDraft(e.target.value)}
          placeholder={t("Tìm theo key, tiêu đề")} aria-label={t("Tìm task")} />
      </label>
      <button type="button" className={cx("btn-ghost h-8 text-xs", count > 0 && "border-primary")} onClick={() => setOpen(true)} aria-haspopup="dialog">
        <Filter size={14} />{t("Bộ lọc")}
        {count > 0 && <span className="rounded-full bg-primary px-1.5 text-[10px] font-semibold leading-4 text-primary-fg">{count}</span>}
      </button>
      {count > 0 && <button type="button" className="btn-ghost h-8 px-2 text-xs" onClick={clear} title={t("Xoá mọi bộ lọc")} aria-label={t("Xoá mọi bộ lọc")}><X size={14} /></button>}
      {children}
      {open && (
        <Sheet title={t("Bộ lọc")} onClose={() => setOpen(false)} footer={<>
          <button type="button" className="btn-ghost" disabled={count === 0} onClick={clear}>{t("Xoá tất cả")}</button>
          <button type="button" className="btn-primary" onClick={() => setOpen(false)}>{t("Xong")}</button>
        </>}>
          <div className="space-y-5">
            <button type="button" aria-pressed={filter.mine} onClick={() => set({ mine: !filter.mine })} className={cx("btn-ghost h-8 text-xs", filter.mine && "border-primary bg-surface-2")}>
              <UserCheck size={14} />{t("Việc của tôi")}
            </button>
            {extra?.(filter, set)}
            {sections.map((s) => <ChipSection key={s.key} section={s} selected={filter[s.key]} onChange={(v) => set({ [s.key]: v })} />)}
            <fieldset className="space-y-2">
              <legend className="text-xs font-semibold text-fg-muted">{t("Hạn")}</legend>
              <div className="flex flex-wrap items-center gap-2">
                <input className="input h-8 w-auto py-0 text-xs" type="date" value={filter.dueFrom} max={filter.dueTo || undefined} onChange={(e) => set({ dueFrom: e.target.value })} aria-label={t("Hạn từ")} />
                <span className="text-xs text-fg-subtle">→</span>
                <input className="input h-8 w-auto py-0 text-xs" type="date" value={filter.dueTo} min={filter.dueFrom || undefined} onChange={(e) => set({ dueTo: e.target.value })} aria-label={t("Hạn đến")} />
              </div>
            </fieldset>
          </div>
        </Sheet>
      )}
    </div>
  );
}

function ChipSection({ section, selected, onChange }: { section: FilterSection; selected: string[]; onChange: (v: string[]) => void }) {
  const known = new Set(section.options.map((o) => o.id));
  const options = [...section.options, ...selected.filter((id) => !known.has(id)).map((id) => ({ id, label: id }))];
  if (options.length === 0) return null;
  const toggle = (id: string) => onChange(selected.includes(id) ? selected.filter((x) => x !== id) : [...selected, id]);
  return (
    <fieldset className="space-y-2">
      <legend className="text-xs font-semibold text-fg-muted">{section.label}</legend>
      <div className="flex flex-wrap gap-1.5">
        {options.map((o) => (
          <button key={o.id} type="button" aria-pressed={selected.includes(o.id)} onClick={() => toggle(o.id)}
            className={cx("rounded-full border px-2.5 py-0.5 text-xs", selected.includes(o.id) ? "border-primary bg-primary/10 text-fg" : "border-line text-fg-muted hover:bg-surface-2")}>
            {o.label}
          </button>
        ))}
      </div>
    </fieldset>
  );
}
