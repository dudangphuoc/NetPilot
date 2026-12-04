import { cx } from "@copilot/ui";

export function Segmented<T extends string>({ options, value, onChange, label }: { options: { key: T; label: string }[]; value: T; onChange: (v: T) => void; label: string }) {
  return (
    <div role="group" aria-label={label} className="flex h-8 items-center rounded-md border border-line">
      {options.map((o) => (
        <button key={o.key} type="button" aria-pressed={value === o.key} onClick={() => onChange(o.key)}
          className={cx("h-full px-3 text-sm first:rounded-l-md last:rounded-r-md", value === o.key ? "bg-surface-2 text-fg" : "text-fg-muted hover:bg-surface-2")}>
          {o.label}
        </button>
      ))}
    </div>
  );
}
