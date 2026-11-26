import { useRef, useState, type CSSProperties, type KeyboardEvent, type PointerEvent, type ReactNode } from "react";
import { t } from "./i18n";

const read = (key: string, initial: number): number => {
  try { const v = Number(localStorage.getItem(key)); return v > 0 && v < 1 ? v : initial; } catch { return initial; }
};
const write = (key: string, v: number) => { try { localStorage.setItem(key, v.toFixed(3)); } catch { /* storage blocked */ } };

/** Two panes side by side (from lg; stacked below), split evenly unless `initial` says otherwise. Drag the bar or use
 * ← →; Home or a double click resets; the share is remembered per id. Panes are flex columns (a <Card fill> fills). */
export function SplitPane({ id, left, right, min = 320, initial = 0.5 }: { id: string; left: ReactNode; right: ReactNode; min?: number; initial?: number }) {
  const key = `copilot.split.${id}`;
  const [ratio, setRatio] = useState(() => read(key, initial));
  const box = useRef<HTMLDivElement>(null);
  const clamp = (r: number) => {
    const width = box.current?.getBoundingClientRect().width ?? 1000;
    const lo = Math.min(0.45, min / width);
    return Math.min(1 - lo, Math.max(lo, r));
  };
  const set = (r: number) => { const v = clamp(r); setRatio(v); write(key, v); };
  const drag = (e: PointerEvent<HTMLDivElement>) => {
    e.preventDefault();
    const rect = box.current!.getBoundingClientRect();
    let last = ratio;
    const move = (ev: globalThis.PointerEvent) => { last = clamp((ev.clientX - rect.left) / rect.width); setRatio(last); };
    const up = () => { window.removeEventListener("pointermove", move); document.body.style.removeProperty("cursor"); document.body.style.removeProperty("user-select"); write(key, last); };
    document.body.style.cursor = "col-resize";
    document.body.style.userSelect = "none";
    window.addEventListener("pointermove", move);
    window.addEventListener("pointerup", up, { once: true });
  };
  const keys = (e: KeyboardEvent<HTMLDivElement>) => {
    if (e.key === "ArrowLeft") { e.preventDefault(); set(ratio - 0.05); }
    if (e.key === "ArrowRight") { e.preventDefault(); set(ratio + 0.05); }
    if (e.key === "Home") { e.preventDefault(); set(initial); }
  };
  return (
    <div ref={box} className="flex flex-col gap-4 lg:min-h-0 lg:flex-1 lg:flex-row lg:gap-0" style={{ "--split": `${(ratio * 100).toFixed(2)}%` } as CSSProperties}>
      <div className="flex min-w-0 flex-col lg:min-h-0 lg:shrink-0 lg:basis-[var(--split)]">{left}</div>
      <div role="separator" aria-orientation="vertical" aria-valuenow={Math.round(ratio * 100)} aria-valuemin={0} aria-valuemax={100} tabIndex={0}
        aria-label={t("Kéo để chỉnh độ rộng hai cột")} title={t("Kéo để chỉnh độ rộng · nhấp đúp: về mặc định")}
        onPointerDown={drag} onKeyDown={keys} onDoubleClick={() => set(initial)}
        className="group hidden w-4 shrink-0 cursor-col-resize touch-none items-center justify-center outline-none lg:flex">
        <span className="h-12 w-1 rounded-full bg-line transition group-hover:bg-primary group-focus-visible:bg-primary group-active:bg-primary" />
      </div>
      <div className="flex min-w-0 flex-1 flex-col lg:min-h-0">{right}</div>
    </div>
  );
}
