import { useEffect, useLayoutEffect, useMemo, useRef, useState, type PointerEvent as ReactPointerEvent } from "react";
import { Maximize, ZoomIn, ZoomOut } from "lucide-react";
import { t } from "@copilot/ui";
import { colourOf } from "./colours";
import { alwaysLabelled, BoxIndex, degrees, fitView, forceLayout, labelZoom, radiusOf, zoomAt, type View } from "./layout";

export type CanvasNode = { key: string; name: string; type: string; degree: number };
export type CanvasEdge = { from: string; to: string; type: string };

type Drag = { id: number; sx: number; sy: number; vx: number; vy: number; key: string | null; moved: boolean };

const font = 11;
const edgeFont = 10;

function shorten(name: string): string {
  return name.length > 32 ? `${name.slice(0, 31)}…` : name;
}

function textWidth(text: string, size: number): number {
  return text.length * size * 0.6;
}

export function GraphCanvas({ nodes, edges, selected: chosen, onSelect }: { nodes: CanvasNode[]; edges: CanvasEdge[]; selected: string | null; onSelect: (key: string | null) => void }) {
  const host = useRef<HTMLDivElement>(null);
  const svg = useRef<SVGSVGElement>(null);
  const drag = useRef<Drag | null>(null);
  const [size, setSize] = useState({ w: 0, h: 0 });
  const [view, setView] = useState<View>({ k: 1, x: 0, y: 0 });
  const [hovered, setHover] = useState<string | null>(null);
  const fitted = useRef<{ pos: unknown; w: number; h: number } | null>(null);
  const [panning, setPanning] = useState(false);

  const degree = useMemo(() => degrees(nodes, edges), [nodes, edges]);
  const pos = useMemo(() => forceLayout(nodes, edges, degree), [nodes, edges, degree]);
  const ranked = useMemo(() => [...nodes].sort((a, b) => (degree.get(b.key) ?? 0) - (degree.get(a.key) ?? 0) || a.name.localeCompare(b.name)), [nodes, degree]);
  const top = useMemo(() => new Set(ranked.slice(0, alwaysLabelled).map((n) => n.key)), [ranked]);

  useLayoutEffect(() => {
    const el = host.current;
    if (!el) return;
    const measure = () => setSize((s) => (s.w === el.clientWidth && s.h === el.clientHeight ? s : { w: el.clientWidth, h: el.clientHeight }));
    measure();
    const ro = new ResizeObserver(measure);
    ro.observe(el);
    return () => ro.disconnect();
  }, []);

  useLayoutEffect(() => {
    if (size.w <= 0 || size.h <= 0) return;
    const last = fitted.current;
    fitted.current = { pos, w: size.w, h: size.h };
    if (!last || last.pos !== pos) { setView(fitView(pos.values(), size.w, size.h)); return; }
    const dw = (size.w - last.w) / 2, dh = (size.h - last.h) / 2;
    if (dw !== 0 || dh !== 0) setView((v) => ({ ...v, x: v.x + dw, y: v.y + dh }));
  }, [pos, size.w, size.h]);

  useEffect(() => {
    const el = svg.current;
    if (!el) return;
    const wheel = (e: WheelEvent) => {
      e.preventDefault();
      const r = el.getBoundingClientRect();
      const delta = e.deltaMode === 1 ? e.deltaY * 16 : e.deltaY;
      setView((v) => zoomAt(v, Math.exp(-delta * 0.0015), e.clientX - r.left, e.clientY - r.top));
    };
    el.addEventListener("wheel", wheel, { passive: false });
    return () => el.removeEventListener("wheel", wheel);
  }, []);

  const neighbours = useMemo(() => {
    const out = new Map<string, Set<string>>();
    for (const e of edges) {
      if (!out.has(e.from)) out.set(e.from, new Set());
      if (!out.has(e.to)) out.set(e.to, new Set());
      out.get(e.from)!.add(e.to);
      out.get(e.to)!.add(e.from);
    }
    return out;
  }, [edges]);

  const keys = useMemo(() => new Set(nodes.map((n) => n.key)), [nodes]);
  const hover = hovered && keys.has(hovered) ? hovered : null;
  const selected = chosen && keys.has(chosen) ? chosen : null;
  useEffect(() => { if (hovered && !keys.has(hovered)) setHover(null); }, [hovered, keys]);
  const active = hover ?? selected;
  const lit = useMemo(() => {
    const s = new Set<string>();
    for (const key of [hover, selected]) {
      if (!key) continue;
      s.add(key);
      for (const n of neighbours.get(key) ?? []) s.add(n);
    }
    return s;
  }, [hover, selected, neighbours]);

  const scale = Math.min(1.6, Math.max(0.6, Math.sqrt(view.k)));
  const screen = useMemo(() => {
    const m = new Map<string, { x: number; y: number; r: number }>();
    for (const n of nodes) {
      const p = pos.get(n.key);
      if (p) m.set(n.key, { x: p.x * view.k + view.x, y: p.y * view.k + view.y, r: radiusOf(degree.get(n.key) ?? 0) * scale });
    }
    return m;
  }, [nodes, pos, degree, view, scale]);

  const labels = useMemo(() => {
    const index = new BoxIndex();
    const out: { key: string; text: string; x: number; y: number }[] = [];
    const rank = (key: string) => (key === selected || key === hover ? 0 : lit.has(key) ? 1 : top.has(key) ? 2 : 3);
    const order = ranked.filter((n) => rank(n.key) < 3 || view.k >= labelZoom).sort((a, b) => rank(a.key) - rank(b.key));
    for (const n of order) {
      const p = screen.get(n.key);
      if (!p || p.x < -200 || p.y < -20 || p.x > size.w + 20 || p.y > size.h + 20) continue;
      const text = shorten(n.name);
      const x = p.x + p.r + 3, y = p.y + font / 2 - 1;
      const box = { x0: x - 2, y0: y - font, x1: x + textWidth(text, font) + 2, y1: y + 3 };
      if (index.hits(box)) continue;
      index.add(box);
      out.push({ key: n.key, text, x, y });
    }
    const edgeLabels: { id: number; text: string; x: number; y: number }[] = [];
    if (hover)
      edges.forEach((e, id) => {
        if (e.from !== hover && e.to !== hover) return;
        const a = screen.get(e.from), b = screen.get(e.to);
        if (!a || !b) return;
        const x = (a.x + b.x) / 2, y = (a.y + b.y) / 2, w = textWidth(e.type, edgeFont);
        const box = { x0: x - w / 2 - 2, y0: y - edgeFont, x1: x + w / 2 + 2, y1: y + 3 };
        if (index.hits(box)) return;
        index.add(box);
        edgeLabels.push({ id, text: e.type, x, y });
      });
    return { nodes: out, edges: edgeLabels };
  }, [ranked, screen, selected, hover, lit, top, view.k, size.w, size.h, edges]);

  const zoomBy = (factor: number) => setView((v) => zoomAt(v, factor, size.w / 2, size.h / 2));
  const fit = () => setView(fitView(pos.values(), size.w, size.h));

  const down = (e: ReactPointerEvent<SVGSVGElement>) => {
    if (e.button !== 0) return;
    const target = (e.target as Element).closest("[data-key]");
    drag.current = { id: e.pointerId, sx: e.clientX, sy: e.clientY, vx: view.x, vy: view.y, key: target?.getAttribute("data-key") ?? null, moved: false };
    e.currentTarget.setPointerCapture(e.pointerId);
  };
  const move = (e: ReactPointerEvent<SVGSVGElement>) => {
    const d = drag.current;
    if (!d || d.id !== e.pointerId) return;
    const ox = e.clientX - d.sx, oy = e.clientY - d.sy;
    if (!d.moved && Math.hypot(ox, oy) < 4) return;
    if (!d.moved) { d.moved = true; setPanning(true); setHover(null); }
    setView((v) => ({ ...v, x: d.vx + ox, y: d.vy + oy }));
  };
  const up = (e: ReactPointerEvent<SVGSVGElement>) => {
    const d = drag.current;
    if (!d || d.id !== e.pointerId) return;
    drag.current = null;
    setPanning(false);
    if (!d.moved) onSelect(d.key);
  };

  return (
    <div ref={host} className="relative h-full w-full overflow-hidden rounded-md border border-line bg-surface-2">
      <svg
        ref={svg}
        width={size.w}
        height={size.h}
        className={panning ? "block cursor-grabbing select-none" : "block cursor-grab select-none"}
        style={{ touchAction: "none" }}
        role="img"
        aria-label={t("Đồ thị tri thức")}
        onPointerDown={down}
        onPointerMove={move}
        onPointerUp={up}
        onPointerCancel={up}
      >
        <defs>
          <marker id="kg-arrow" viewBox="0 0 10 10" refX="9" refY="5" markerWidth="6" markerHeight="6" orient="auto-start-reverse" className="text-fg-subtle">
            <path d="M0,0 L10,5 L0,10 z" fill="currentColor" />
          </marker>
          <marker id="kg-arrow-on" viewBox="0 0 10 10" refX="9" refY="5" markerWidth="6" markerHeight="6" orient="auto-start-reverse" className="text-primary">
            <path d="M0,0 L10,5 L0,10 z" fill="currentColor" />
          </marker>
        </defs>
        <g>
          {edges.map((e, i) => {
            const a = screen.get(e.from), b = screen.get(e.to);
            if (!a || !b) return null;
            const on = !!active && (e.from === active || e.to === active);
            const dx = b.x - a.x, dy = b.y - a.y, d = Math.hypot(dx, dy) || 1;
            const ex = b.x - (dx / d) * (b.r + 1), ey = b.y - (dy / d) * (b.r + 1);
            return (
              <line
                key={i}
                x1={a.x}
                y1={a.y}
                x2={ex}
                y2={ey}
                stroke="currentColor"
                className={on ? "text-primary" : "text-fg-subtle"}
                strokeWidth={on ? 1.6 : 0.8}
                opacity={active && !on ? 0.12 : on ? 0.95 : 0.55}
                markerEnd={d > b.r + 8 ? (on ? "url(#kg-arrow-on)" : "url(#kg-arrow)") : undefined}
              />
            );
          })}
        </g>
        <g>
          {nodes.map((n) => {
            const p = screen.get(n.key);
            if (!p) return null;
            const dim = !!active && !lit.has(n.key);
            return (
              <circle
                key={n.key}
                data-key={n.key}
                cx={p.x}
                cy={p.y}
                r={p.r}
                fill={colourOf(n.type)}
                opacity={dim ? 0.25 : 1}
                stroke="currentColor"
                strokeWidth={n.key === selected ? 3 : 1}
                className={n.key === selected ? "cursor-pointer text-primary" : "cursor-pointer text-surface"}
                onPointerEnter={() => { if (!drag.current) setHover(n.key); }}
                onPointerLeave={() => setHover((h) => (h === n.key ? null : h))}
              >
                <title>{n.name}</title>
              </circle>
            );
          })}
        </g>
        <g className="pointer-events-none">
          {labels.edges.map((l) => (
            <text key={`e${l.id}`} x={l.x} y={l.y} fontSize={edgeFont} textAnchor="middle" className="fill-primary stroke-surface-2" strokeWidth={3} paintOrder="stroke">{l.text}</text>
          ))}
          {labels.nodes.map((l) => (
            <text key={l.key} x={l.x} y={l.y} fontSize={font} className={l.key === selected || l.key === hover ? "fill-fg stroke-surface-2 font-semibold" : "fill-fg stroke-surface-2"} strokeWidth={3} paintOrder="stroke" opacity={active && !lit.has(l.key) ? 0.35 : 1}>{l.text}</text>
          ))}
        </g>
      </svg>
      <div className="absolute right-2 top-2 flex flex-col gap-1">
        <button type="button" className="btn-ghost h-8 w-8 !px-0" title={t("Phóng to")} aria-label={t("Phóng to")} onClick={() => zoomBy(1.4)}><ZoomIn size={14} /></button>
        <button type="button" className="btn-ghost h-8 w-8 !px-0" title={t("Thu nhỏ")} aria-label={t("Thu nhỏ")} onClick={() => zoomBy(1 / 1.4)}><ZoomOut size={14} /></button>
        <button type="button" className="btn-ghost h-8 w-8 !px-0" title={t("Vừa khung")} aria-label={t("Vừa khung")} onClick={fit}><Maximize size={14} /></button>
      </div>
      <div className="pointer-events-none absolute bottom-2 left-2 rounded bg-surface/80 px-1.5 py-0.5 text-[11px] tabular-nums text-fg-muted">{Math.round(view.k * 100)}%</div>
    </div>
  );
}
