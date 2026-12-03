import { useState, type ReactNode } from "react";
import { cx, t } from "@copilot/ui";

type Props = { title: string; color?: string; count: number; canDrop: boolean; onDrop: (itemId: string) => void; children: ReactNode };

export function BoardColumn({ title, color, count, canDrop, onDrop, children }: Props) {
  const [over, setOver] = useState(false);
  return (
    <div className={cx("flex w-72 shrink-0 flex-col rounded-lg bg-surface-2/50 p-2", over && "ring-2 ring-primary")}
      onDragOver={(e) => { if (!canDrop) return; e.preventDefault(); setOver(true); }} onDragLeave={() => setOver(false)}
      onDrop={(e) => { e.preventDefault(); setOver(false); onDrop(e.dataTransfer.getData("text/plain")); }}>
      <div className="mb-2 flex items-center gap-2 px-1 text-xs font-semibold text-fg-subtle">
        <span className="h-2.5 w-2.5 shrink-0 rounded-full border border-line" style={color ? { background: color } : undefined} />
        <span className="truncate">{title}</span><span className="font-normal">{count}</span>
      </div>
      <div className="min-h-12 space-y-1.5">
        {children}
        {count === 0 && <div className="px-1 py-3 text-center text-xs text-fg-subtle">{t("Kéo task vào đây")}</div>}
      </div>
    </div>
  );
}
