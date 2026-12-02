import { cx } from "@copilot/ui";

export function Meter({ value, max, label, progress }: { value: number; max: number; label: string; progress?: boolean }) {
  const ratio = max > 0 ? Math.min(1, value / max) : 0;
  const tone = progress ? "bg-primary" : ratio >= 1 ? "bg-danger" : ratio >= 0.85 ? "bg-warning" : "bg-primary";
  return (
    <div className="h-2 w-full overflow-hidden rounded-full bg-surface-2" role="progressbar" aria-label={label} aria-valuemin={0} aria-valuemax={max} aria-valuenow={value}>
      <div className={cx("h-2 rounded-full transition-[width]", tone)} style={{ width: `${ratio * 100}%` }} />
    </div>
  );
}
