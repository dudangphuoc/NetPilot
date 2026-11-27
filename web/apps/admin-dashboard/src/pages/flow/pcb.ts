/** PCB-board geometry for the data-flow view (look borrowed from agentic's Monitoring board, drawn without a graph
 * library): chips at fixed places, Manhattan traces with chamfered corners, a heat ramp for load. */
export type Pt = { x: number; y: number };
export type Chip = { id: string; x: number; y: number; w: number; h: number; label: string; sub: string; fill: string; text: string; glow: string };
export type Side = "N" | "S" | "E" | "W";
/** A trace; mid pins its lane so parallel traces do not share one; badge shows the label on the target chip
 * instead of on the trace (dense lanes). */
export type Link = { id: string; from: string; to: string; out: Side; in: Side; mid?: number; badge?: boolean; counter?: string; label: (v: number, d: string) => string };

export const PIN = { len: 5, w: 2.4, pitch: 12 };

/** A pin point on a chip side; slot spreads several traces leaving the same side. */
export function pinAt(c: Chip, side: Side, slot: number, slots: number): Pt {
  const f = (slot + 1) / (slots + 1);
  if (side === "E") return { x: c.x + c.w + PIN.len, y: c.y + c.h * f };
  if (side === "W") return { x: c.x - PIN.len, y: c.y + c.h * f };
  if (side === "S") return { x: c.x + c.w * f, y: c.y + c.h + PIN.len };
  return { x: c.x + c.w * f, y: c.y - PIN.len };
}

/** Manhattan route: leave along the side's normal, turn at the midpoint, enter along the target side's normal. */
export function route(a: Pt, out: Side, b: Pt, into: Side, mid?: number): Pt[] {
  const horizontal = (s: Side) => s === "E" || s === "W";
  if (horizontal(out) && horizontal(into)) {
    const mx = mid ?? Math.round((a.x + b.x) / 2);
    return [a, { x: mx, y: a.y }, { x: mx, y: b.y }, b];
  }
  if (!horizontal(out) && !horizontal(into)) {
    const my = mid ?? Math.round((a.y + b.y) / 2);
    return [a, { x: a.x, y: my }, { x: b.x, y: my }, b];
  }
  return horizontal(out) ? [a, { x: b.x, y: a.y }, b] : [a, { x: a.x, y: b.y }, b];
}

export function chamferPath(pts: Pt[], radius = 9): string {
  let d = `M${pts[0].x} ${pts[0].y}`;
  for (let i = 1; i < pts.length - 1; i++) {
    const [p, c, n] = [pts[i - 1], pts[i], pts[i + 1]];
    const inLen = Math.hypot(c.x - p.x, c.y - p.y) || 1, outLen = Math.hypot(n.x - c.x, n.y - c.y) || 1;
    const r = Math.min(radius, inLen / 2, outLen / 2);
    d += `L${c.x - ((c.x - p.x) / inLen) * r} ${c.y - ((c.y - p.y) / inLen) * r}L${c.x + ((n.x - c.x) / outLen) * r} ${c.y + ((n.y - c.y) / outLen) * r}`;
  }
  const last = pts[pts.length - 1];
  return `${d}L${last.x} ${last.y}`;
}

/** Points along a polyline at a fraction 0…1 of its length (particles). */
export function along(pts: Pt[], t: number): Pt {
  const lens = pts.slice(1).map((p, i) => Math.hypot(p.x - pts[i].x, p.y - pts[i].y));
  let left = Math.max(0, Math.min(1, t)) * lens.reduce((a, b) => a + b, 0);
  for (let i = 0; i < lens.length; i++) {
    if (left <= lens[i]) { const u = lens[i] ? left / lens[i] : 0; return { x: pts[i].x + (pts[i + 1].x - pts[i].x) * u, y: pts[i].y + (pts[i + 1].y - pts[i].y) * u }; }
    left -= lens[i];
  }
  return pts[pts.length - 1];
}

const RAMP = [[0x3a, 0x45, 0x57], [0x4c, 0x5f, 0xd7], [0x9b, 0x4f, 0xd4], [0xe0, 0x71, 0x3c], [0xfb, 0xbf, 0x24]];

/** Idle copper grey → blue → purple → orange → yellow, by load 0…1. */
export function heat(t: number): string {
  const x = Math.max(0, Math.min(0.999, t)) * (RAMP.length - 1), i = Math.floor(x), u = x - i;
  const c = RAMP[i].map((v, k) => Math.round(v + (RAMP[i + 1][k] - v) * u));
  return `rgb(${c[0]},${c[1]},${c[2]})`;
}

/** Calls per minute → 0…1 on a log scale (1/min ≈ 0.2, 60/min ≈ 0.75). */
export function load(perMinute: number): number {
  return perMinute <= 0 ? 0 : Math.min(1, 0.2 + Math.log10(perMinute) * 0.32);
}
