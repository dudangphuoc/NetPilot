import { useEffect, useRef, useState, type PointerEvent as ReactPointerEvent } from "react";
import { Link } from "@tanstack/react-router";
import type { ProjectField, ProjectItemGroup, ProjectView, ProjectViewItem, TaskItem } from "@copilot/client";
import { cx, Empty, t } from "@copilot/ui";
import { clamp, readNumber, roadmapNameKey, roadmapNameWidth, writeNumber } from "./layoutStore";
import type { FieldInput } from "./taskData";

const DAY = 86_400_000;
const SCALE: Record<string, number> = { month: 24, quarter: 8, year: 2.5 };
const SPAN: Record<string, number> = { month: 90, quarter: 180, year: 365 };

type Drag = { itemId: string; edge: "start" | "target"; x: number; delta: number };
type Props = {
  projectId: string; view: ProjectView; groups: ProjectItemGroup[]; fields: ProjectField[]; activeId?: string; canWrite: boolean;
  onSet: (item: TaskItem, fieldId: string, value: FieldInput) => void;
  showProject?: boolean; canWriteItem?: (item: TaskItem) => boolean;
};

const day = (s: string) => Math.floor(Date.UTC(+s.slice(0, 4), +s.slice(5, 7) - 1, +s.slice(8, 10)) / DAY);
const iso = (d: number) => new Date(d * DAY).toISOString().slice(0, 10);

export function RoadmapView({ projectId, view, groups, fields, activeId, canWrite, onSet, showProject, canWriteItem }: Props) {
  const zoom = SCALE[view.config?.zoom ?? ""] ? view.config!.zoom : "month";
  const px = SCALE[zoom];
  const startField = fields.find((f) => f.id === view.config?.startField);
  const targetField = fields.find((f) => f.id === view.config?.targetField);
  const movable = canWrite && startField?.kind === "date" && targetField?.kind === "date";
  const rows = groups.flatMap((g) => g.items);
  const [origin, end] = range(rows, SPAN[zoom]);
  const [drag, setDrag] = useDrag(px, (d) => {
    const row = rows.find((r) => r.item?.id === d.itemId);
    const field = d.edge === "start" ? startField : targetField;
    const from = d.edge === "start" ? row?.start : row?.target;
    if (row?.item && field && from && d.delta) onSet(row.item, field.id, { dateValue: iso(day(from) + d.delta) });
  });
  const width = (end - origin + 1) * px;
  const [name, setName] = useState(() => readNumber(roadmapNameKey, roadmapNameWidth.def, roadmapNameWidth.min, roadmapNameWidth.max));
  return (
    <div className="min-h-0 flex-1 overflow-auto rounded-md border border-line">
      <div className="relative" style={{ width: width + name }}>
        <Months origin={origin} end={end} px={px} name={name} onResize={setName} />
        {groups.map((g) => (
          <div key={g.key}>
            {(groups.length > 1 || g.key) && <div className="sticky left-0 border-b border-line bg-surface-2/60 px-2 py-1 text-xs font-semibold">{g.name || t("Không có giá trị")}</div>}
            {g.items.map((row) => row.item && (
              <Bar key={row.item.id} row={row} origin={origin} px={px} name={name} projectId={showProject ? row.item.projectId : projectId} active={row.item.id === activeId}
                movable={movable && (canWriteItem?.(row.item) ?? true)}
                drag={drag?.itemId === row.item.id ? drag : null} onGrab={(edge, x) => setDrag({ itemId: row.item!.id, edge, x, delta: 0 })} />
            ))}
          </div>
        ))}
        <Today origin={origin} px={px} name={name} />
      </div>
      {!showProject && !startField && !fields.some((f) => f.kind === "iteration") && <Empty>{t("View này chưa chọn trường ngày bắt đầu và kết thúc.")}</Empty>}
    </div>
  );
}

function range(rows: ProjectViewItem[], span: number): [number, number] {
  const today = Math.floor(Date.now() / DAY);
  const days = rows.flatMap((r) => [r.start, r.target]).filter(Boolean).map(day);
  const first = Math.min(today - 14, ...days);
  const last = Math.max(first + span, ...days.map((d) => d + 14));
  const origin = day(iso(first).slice(0, 8) + "01");
  return [origin, last];
}

function useDrag(px: number, onDone: (d: Drag) => void): [Drag | null, (d: Drag) => void] {
  const [drag, setDrag] = useState<Drag | null>(null);
  const live = useRef<Drag | null>(null);
  live.current = drag;
  useEffect(() => {
    if (!drag) return;
    const move = (e: PointerEvent) => setDrag((d) => d && { ...d, delta: Math.round((e.clientX - d.x) / px) });
    const up = () => { if (live.current) onDone(live.current); setDrag(null); };
    window.addEventListener("pointermove", move);
    window.addEventListener("pointerup", up, { once: true });
    return () => { window.removeEventListener("pointermove", move); window.removeEventListener("pointerup", up); };
  }, [drag?.itemId, drag?.edge, px]);
  return [drag, setDrag];
}

type BarProps = {
  row: ProjectViewItem; origin: number; px: number; name: number; projectId: string; active: boolean; movable: boolean; drag: Drag | null;
  onGrab: (edge: "start" | "target", x: number) => void;
};

function Bar({ row, origin, px, name, projectId, active, movable, drag, onGrab }: BarProps) {
  const item = row.item!;
  const s = row.start ? day(row.start) + (drag?.edge === "start" ? drag.delta : 0) : null;
  const e = row.target ? day(row.target) + (drag?.edge === "target" ? drag.delta : 0) : null;
  const from = s ?? e;
  const to = Math.max(e ?? s ?? 0, from ?? 0);
  return (
    <div className={cx("relative flex h-9 items-center border-b border-line", active && "bg-surface-2/60")}>
      <Link to="/p/$projectId/i/$itemId" params={{ projectId, itemId: item.id }} search={true} className="sticky left-0 z-10 flex h-full shrink-0 items-center gap-2 truncate border-r border-line bg-surface px-2 text-sm hover:underline" style={{ width: name }}>
        <span className="mono text-xs text-fg-muted">{item.key}</span><span className="truncate">{item.title}</span>
      </Link>
      {from !== null && (
        <div className={cx("absolute h-5 rounded bg-primary/70 text-[10px] leading-5 text-white", item.statusCategory === "done" && "bg-primary/40")}
          style={{ left: name + (from - origin) * px, width: Math.max((to - from + 1) * px, 6) }} title={`${row.start || "?"} → ${row.target || "?"}`}>
          {movable && s !== null && <span className="absolute inset-y-0 left-0 w-1.5 cursor-ew-resize rounded-l bg-black/20" onPointerDown={(ev) => { ev.preventDefault(); onGrab("start", ev.clientX); }} />}
          {movable && e !== null && <span className="absolute inset-y-0 right-0 w-1.5 cursor-ew-resize rounded-r bg-black/20" onPointerDown={(ev) => { ev.preventDefault(); onGrab("target", ev.clientX); }} />}
        </div>
      )}
      {from === null && <span className="absolute text-xs text-fg-subtle" style={{ left: name + 8 }}>{t("Chưa có ngày")}</span>}
    </div>
  );
}

function Months({ origin, end, px, name, onResize }: { origin: number; end: number; px: number; name: number; onResize: (width: number) => void }) {
  const ticks: { at: number; label: string }[] = [];
  for (let d = origin; d <= end;) {
    const date = new Date(d * DAY);
    ticks.push({ at: d, label: date.toISOString().slice(0, 7) });
    d = Math.floor(Date.UTC(date.getUTCFullYear(), date.getUTCMonth() + 1, 1) / DAY);
  }
  return (
    <div className="sticky top-0 z-20 flex h-7 border-b border-line bg-surface text-xs text-fg-subtle">
      <div className="sticky left-0 z-10 shrink-0 border-r border-line bg-surface" style={{ width: name }}>
        <ResizeHandle width={name} onResize={onResize} />
      </div>
      <div className="relative flex-1">
        {ticks.map((tick) => <span key={tick.at} className="absolute top-0 h-full border-l border-line pl-1 leading-7" style={{ left: (tick.at - origin) * px }}>{tick.label}</span>)}
      </div>
    </div>
  );
}

function ResizeHandle({ width, onResize }: { width: number; onResize: (width: number) => void }) {
  const grab = (ev: ReactPointerEvent) => {
    ev.preventDefault();
    const x = ev.clientX;
    let last = width;
    const move = (e: PointerEvent) => { last = clamp(width + e.clientX - x, roadmapNameWidth.min, roadmapNameWidth.max); onResize(last); };
    const up = () => { window.removeEventListener("pointermove", move); writeNumber(roadmapNameKey, last); };
    window.addEventListener("pointermove", move);
    window.addEventListener("pointerup", up, { once: true });
  };
  return <span role="separator" aria-orientation="vertical" aria-label={t("Kéo để đổi độ rộng")} className="absolute inset-y-0 -right-1 w-2 cursor-col-resize hover:bg-primary/30" onPointerDown={grab} />;
}

function Today({ origin, px, name }: { origin: number; px: number; name: number }) {
  const left = name + (Math.floor(Date.now() / DAY) - origin) * px;
  return <div className="pointer-events-none absolute bottom-0 top-7 w-px bg-danger/60" style={{ left }} />;
}
