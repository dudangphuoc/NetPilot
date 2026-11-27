import { memo, useEffect, useImperativeHandle, useMemo, useRef, type Ref } from "react";
import { along, chamferPath, heat, PIN, pinAt, route, type Chip, type Link, type Pt, type Side } from "./pcb";

export type BoardHandle = { spawn: (linkId: string, count: number, failed?: boolean) => void };
type Wire = { link: Link; pts: Pt[]; d: string };
type Particle = { pts: Pt[]; t: number; speed: number; colour: string };

export const VIEW = { w: 1000, h: 520 };

/** Wires of the board: pins spread per chip side, Manhattan routes, chamfered paths (computed once). */
export function wiresOf(chips: Chip[], links: Link[]): Wire[] {
  const byId = new Map(chips.map((c) => [c.id, c]));
  const slots = new Map<string, string[]>();
  const use = (chip: string, side: Side, id: string) => { const k = `${chip}:${side}`; slots.set(k, [...(slots.get(k) ?? []), id]); };
  for (const l of links) { use(l.from, l.out, l.id); use(l.to, l.in, l.id); }
  const pin = (chip: string, side: Side, id: string) => {
    const list = slots.get(`${chip}:${side}`)!;
    return pinAt(byId.get(chip)!, side, list.indexOf(id), list.length);
  };
  return links.map((link) => {
    const pts = route(pin(link.from, link.out, link.id), link.out, pin(link.to, link.in, link.id), link.in, link.mid);
    return { link, pts, d: chamferPath(pts) };
  });
}

/** The data-flow board: substrate, copper traces coloured by load, chips with pins and silkscreen, and a canvas on top
 * where particles run along a trace for each real call counted since the previous poll. */
export function Board({ chips, links, values, details, minutes, ref }: {
  chips: Chip[]; links: Link[]; values: Map<string, number>; details: Map<string, string>; minutes: number; ref: Ref<BoardHandle>;
}) {
  const wires = useMemo(() => wiresOf(chips, links), [chips, links]);
  const canvas = useRef<HTMLCanvasElement>(null);
  const particles = useRef<Particle[]>([]);
  const frame = useRef(0);
  const last = useRef(0);

  useImperativeHandle(ref, () => ({
    spawn: (linkId, count, failed) => {
      const wire = wires.find((w) => w.link.id === linkId);
      if (!wire) return;
      for (let i = 0; i < Math.min(count, 6); i++)
        window.setTimeout(() => {
          if (document.hidden || particles.current.length > 80) return;
          particles.current.push({ pts: wire.pts, t: 0, speed: 0.55 + Math.random() * 0.25, colour: failed ? "#e05252" : "#7cc4ff" });
          start();
        }, i * 700 + Math.random() * 300);
    },
  }), [wires]);

  const start = () => { if (!frame.current) frame.current = requestAnimationFrame(draw); };
  function draw(now: number) {
    const c = canvas.current, ctx = c?.getContext("2d");
    frame.current = 0;
    if (!c || !ctx) return;
    const dt = last.current ? Math.min(0.05, (now - last.current) / 1000) : 0.016;
    last.current = particles.current.length > 0 ? now : 0;
    const dpr = window.devicePixelRatio || 1, scale = c.clientWidth / VIEW.w;
    if (c.width !== Math.round(c.clientWidth * dpr)) { c.width = Math.round(c.clientWidth * dpr); c.height = Math.round(c.clientHeight * dpr); }
    ctx.setTransform(dpr * scale, 0, 0, dpr * scale, 0, 0);
    ctx.clearRect(0, 0, VIEW.w, VIEW.h);
    particles.current = particles.current.filter((p) => (p.t += p.speed * dt) < 1);
    for (const p of particles.current)
      for (let k = 0; k < 5; k++) {
        const at = along(p.pts, p.t - k * 0.018);
        ctx.globalAlpha = 1 - k * 0.2;
        ctx.fillStyle = p.colour;
        ctx.beginPath(); ctx.arc(at.x, at.y, 3.2 - k * 0.45, 0, Math.PI * 2); ctx.fill();
      }
    ctx.globalAlpha = 1;
    if (particles.current.length > 0) frame.current = requestAnimationFrame(draw);
  }
  useEffect(() => () => cancelAnimationFrame(frame.current), []);

  return (
    <div className="relative w-full overflow-hidden rounded-lg" style={{ aspectRatio: `${VIEW.w} / ${VIEW.h}`, background: "#0c1118" }}>
      <BoardSvg wires={wires} chips={chips} values={values} details={details} minutes={minutes} />
      <canvas ref={canvas} className="pointer-events-none absolute inset-0 h-full w-full" />
    </div>
  );
}

const BoardSvg = memo(function BoardSvg({ wires, chips, values, details, minutes }: {
  wires: Wire[]; chips: Chip[]; values: Map<string, number>; details: Map<string, string>; minutes: number;
}) {
  const lit = new Set(wires.flatMap((w) => [`${w.pts[0].x},${w.pts[0].y}`, `${w.pts.at(-1)!.x},${w.pts.at(-1)!.y}`]));
  return (
    <svg viewBox={`0 0 ${VIEW.w} ${VIEW.h}`} className="absolute inset-0 h-full w-full" role="img" aria-label="data flow board">
      <defs>
        <pattern id="pcb-dots" width="16" height="16" patternUnits="userSpaceOnUse"><circle cx="1" cy="1" r="0.9" fill="#1c2633" /></pattern>
        <linearGradient id="pcb-gloss" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stopColor="#fff" stopOpacity="0.18" /><stop offset="0.55" stopColor="#000" stopOpacity="0.08" /><stop offset="1" stopColor="#000" stopOpacity="0.25" /></linearGradient>
      </defs>
      <rect width={VIEW.w} height={VIEW.h} fill="url(#pcb-dots)" />
      {wires.map((w) => {
        const v = w.link.counter ? values.get(w.link.counter) ?? 0 : 0;
        const colour = w.link.counter ? heat(v > 0 ? Math.min(1, 0.25 + Math.log10(1 + v / Math.max(1, minutes)) * 0.45) : 0) : "#3a4557";
        const width = v > 0 ? 2.4 : 1.6;
        return (
          <g key={w.link.id}>
            <path d={w.d} fill="none" stroke={colour} strokeWidth={width + 4} opacity={0.12} strokeLinejoin="round" />
            <path d={w.d} fill="none" stroke={colour} strokeWidth={width} strokeLinejoin="round" strokeLinecap="round" />
            <path d={w.d} fill="none" stroke="rgba(255,232,214,0.5)" strokeWidth={width * 0.35} opacity={0.45} strokeLinejoin="round" />
          </g>
        );
      })}
      {chips.map((c) => <ChipShape key={c.id} c={c} lit={lit} />)}
      {wires.map((w) => {
        if (w.link.badge) return null;
        const text = labelOf(w.link, values, details);
        if (!text) return null;
        const m = along(w.pts, 0.5);
        return <text key={w.link.id + "t"} x={m.x} y={m.y - 6} textAnchor="middle" fontSize={10.5} fill="#c9d4e2" stroke="#0c1118" strokeWidth={3} paintOrder="stroke"
          fontFamily="ui-monospace, monospace">{text}</text>;
      })}
      {chips.map((c) => {
        const text = wires.filter((w) => w.link.badge && w.link.to === c.id).map((w) => labelOf(w.link, values, details)).filter(Boolean).join(" · ");
        if (!text) return null;
        const width = text.length * 5.5 + 10;
        return (
          <g key={c.id + "b"}>
            <rect x={c.x + c.w - width - 4} y={c.y - 7} width={width} height={14} rx={7} fill="#0c1118" stroke={c.glow} strokeWidth={1} />
            <text x={c.x + c.w - 9} y={c.y + 3} textAnchor="end" fontSize={9} fill="#e6edf5" fontFamily="ui-monospace, monospace">{text}</text>
          </g>
        );
      })}
    </svg>
  );
});

function labelOf(link: Link, values: Map<string, number>, details: Map<string, string>): string {
  return link.label(link.counter ? values.get(link.counter) ?? 0 : 0, details.get(link.counter ?? "") ?? "");
}

function ChipShape({ c, lit }: { c: Chip; lit: Set<string> }) {
  const pins: { x: number; y: number; w: number; h: number; on: boolean }[] = [];
  for (let x = c.x + PIN.pitch / 2; x < c.x + c.w; x += PIN.pitch) {
    pins.push({ x: x - PIN.w / 2, y: c.y - PIN.len, w: PIN.w, h: PIN.len, on: false }, { x: x - PIN.w / 2, y: c.y + c.h, w: PIN.w, h: PIN.len, on: false });
  }
  for (let y = c.y + PIN.pitch / 2; y < c.y + c.h; y += PIN.pitch) {
    pins.push({ x: c.x - PIN.len, y: y - PIN.w / 2, w: PIN.len, h: PIN.w, on: false }, { x: c.x + c.w, y: y - PIN.w / 2, w: PIN.len, h: PIN.w, on: false });
  }
  const litPins = [...lit].map((k) => k.split(",").map(Number)).filter(([x, y]) => x >= c.x - PIN.len - 1 && x <= c.x + c.w + PIN.len + 1 && y >= c.y - PIN.len - 1 && y <= c.y + c.h + PIN.len + 1);
  return (
    <g>
      {pins.map((p, i) => <rect key={i} x={p.x} y={p.y} width={p.w} height={p.h} rx={0.6} fill="#5d6878" />)}
      {litPins.map(([x, y], i) => <circle key={"l" + i} cx={x} cy={y} r={2.6} fill="#e8b597" />)}
      <rect x={c.x - 3} y={c.y - 3} width={c.w + 6} height={c.h + 6} rx={7} fill={c.glow} opacity={0.35} />
      <rect x={c.x} y={c.y} width={c.w} height={c.h} rx={4} fill={c.fill} />
      <rect x={c.x} y={c.y} width={c.w} height={c.h} rx={4} fill="url(#pcb-gloss)" />
      <text x={c.x + c.w / 2} y={c.y + c.h / 2 - (c.sub ? 3 : -4)} textAnchor="middle" fontSize={11} fontWeight={700} letterSpacing="0.08em" fill={c.text}
        fontFamily="ui-monospace, monospace">{c.label.toUpperCase()}</text>
      {c.sub && <text x={c.x + c.w / 2} y={c.y + c.h / 2 + 12} textAnchor="middle" fontSize={9} fill={c.text} opacity={0.85} fontFamily="ui-monospace, monospace">{c.sub}</text>}
      <text x={c.x + 6} y={c.y + 10} fontSize={6} fill="rgba(255,255,255,0.45)" fontFamily="ui-monospace, monospace">{c.id.slice(0, 8).toUpperCase()}</text>
    </g>
  );
}
