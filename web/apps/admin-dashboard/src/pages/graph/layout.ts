export type LayoutNode = { key: string; degree: number };
export type LayoutEdge = { from: string; to: string };
export type Point = { x: number; y: number };
export type View = { k: number; x: number; y: number };
export type Box = { x0: number; y0: number; x1: number; y1: number };

export const minZoom = 0.2;
export const maxZoom = 6;
export const labelZoom = 1.6;
export const alwaysLabelled = 30;

const steps = 300;
const ideal = 60;
const gravity = 0.15;
const spacing = 36;

export function clampZoom(k: number): number {
  return Math.min(maxZoom, Math.max(minZoom, k));
}

export function degrees(nodes: LayoutNode[], edges: LayoutEdge[]): Map<string, number> {
  const local = new Map<string, number>();
  for (const e of edges) {
    local.set(e.from, (local.get(e.from) ?? 0) + 1);
    local.set(e.to, (local.get(e.to) ?? 0) + 1);
  }
  return new Map(nodes.map((n) => [n.key, Math.max(n.degree, local.get(n.key) ?? 0)]));
}

export function radiusOf(degree: number): number {
  return Math.min(16, 4 + 2.2 * Math.sqrt(degree));
}

export function forceLayout(nodes: LayoutNode[], edges: LayoutEdge[], degree: Map<string, number>): Map<string, Point> {
  const n = nodes.length;
  const order = nodes.map((node, i) => ({ key: node.key, d: degree.get(node.key) ?? 0, i })).sort((a, b) => b.d - a.d || a.i - b.i);
  const index = new Map<string, number>(order.map((o, i) => [o.key, i]));
  const x = new Float64Array(n), y = new Float64Array(n), dx = new Float64Array(n), dy = new Float64Array(n);
  for (let i = 0; i < n; i++) {
    const a = i * 2.399963229728653, r = ideal * 0.6 * Math.sqrt(i);
    x[i] = Math.cos(a) * r;
    y[i] = Math.sin(a) * r;
  }
  const pairs: [number, number][] = [];
  for (const e of edges) {
    const a = index.get(e.from), b = index.get(e.to);
    if (a !== undefined && b !== undefined && a !== b) pairs.push([a, b]);
  }
  const k2 = ideal * ideal;
  const start = ideal * Math.max(1, Math.sqrt(n) / 4);
  for (let step = 0; step < steps; step++) {
    dx.fill(0);
    dy.fill(0);
    for (let i = 0; i < n; i++)
      for (let j = i + 1; j < n; j++) {
        let ox = x[i] - x[j], oy = y[i] - y[j];
        if (ox === 0 && oy === 0) { ox = ((i * 7 + j) % 5) - 2 || 1; oy = ((i + j * 3) % 5) - 2 || 1; }
        const d2 = Math.max(ox * ox + oy * oy, 1), f = k2 / d2;
        dx[i] += ox * f; dy[i] += oy * f; dx[j] -= ox * f; dy[j] -= oy * f;
      }
    for (const [a, b] of pairs) {
      const ox = x[a] - x[b], oy = y[a] - y[b], d = Math.sqrt(ox * ox + oy * oy) || 1, f = d / ideal;
      dx[a] -= ox * f; dy[a] -= oy * f; dx[b] += ox * f; dy[b] += oy * f;
    }
    const temp = start * (1 - step / steps) + 0.5;
    for (let i = 0; i < n; i++) {
      dx[i] -= x[i] * gravity * Math.sqrt(n);
      dy[i] -= y[i] * gravity * Math.sqrt(n);
      const len = Math.sqrt(dx[i] * dx[i] + dy[i] * dy[i]);
      if (len === 0) continue;
      const move = Math.min(len, temp) / len;
      x[i] += dx[i] * move;
      y[i] += dy[i] * move;
    }
  }
  const s = normalise(x, y);
  return new Map(order.map((o, i) => [o.key, { x: x[i] * s, y: y[i] * s }]));
}

function normalise(x: Float64Array, y: Float64Array): number {
  const n = x.length;
  if (n < 2) return 1;
  const nearest = new Float64Array(n).fill(Infinity);
  for (let i = 0; i < n; i++)
    for (let j = i + 1; j < n; j++) {
      const d = Math.hypot(x[i] - x[j], y[i] - y[j]);
      if (d < nearest[i]) nearest[i] = d;
      if (d < nearest[j]) nearest[j] = d;
    }
  nearest.sort();
  const median = nearest[n >> 1];
  return median > 0 && isFinite(median) ? spacing / median : 1;
}

export function fitView(points: Iterable<Point>, width: number, height: number, margin = 40): View {
  let x0 = Infinity, y0 = Infinity, x1 = -Infinity, y1 = -Infinity;
  for (const p of points) {
    if (p.x < x0) x0 = p.x;
    if (p.y < y0) y0 = p.y;
    if (p.x > x1) x1 = p.x;
    if (p.y > y1) y1 = p.y;
  }
  if (!isFinite(x0) || width <= 0 || height <= 0) return { k: 1, x: width / 2, y: height / 2 };
  const bw = Math.max(x1 - x0, 1), bh = Math.max(y1 - y0, 1);
  const k = clampZoom(Math.min(2, (width - margin * 2) / bw, (height - margin * 2) / bh));
  return { k, x: width / 2 - ((x0 + x1) / 2) * k, y: height / 2 - ((y0 + y1) / 2) * k };
}

export function zoomAt(view: View, factor: number, cx: number, cy: number): View {
  const k = clampZoom(view.k * factor);
  const r = k / view.k;
  return { k, x: cx - (cx - view.x) * r, y: cy - (cy - view.y) * r };
}

export class BoxIndex {
  private readonly cells = new Map<string, Box[]>();
  private readonly size = 64;

  private keys(b: Box): string[] {
    const out: string[] = [];
    for (let i = Math.floor(b.x0 / this.size); i <= Math.floor(b.x1 / this.size); i++)
      for (let j = Math.floor(b.y0 / this.size); j <= Math.floor(b.y1 / this.size); j++) out.push(`${i}:${j}`);
    return out;
  }

  hits(b: Box): boolean {
    for (const key of this.keys(b))
      for (const o of this.cells.get(key) ?? [])
        if (b.x0 < o.x1 && b.x1 > o.x0 && b.y0 < o.y1 && b.y1 > o.y0) return true;
    return false;
  }

  add(b: Box): void {
    for (const key of this.keys(b)) {
      const list = this.cells.get(key);
      if (list) list.push(b); else this.cells.set(key, [b]);
    }
  }
}
