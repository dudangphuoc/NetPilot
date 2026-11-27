import { useMemo, useState } from "react";

export type GNode = { key: string; name: string; type: string };
export type GEdge = { from: string; to: string; type: string };
type P = { x: number; y: number; vx: number; vy: number };

const colours: Record<string, string> = {
  person: "#f59e0b", organization: "#3b82f6", product: "#10b981", place: "#ef4444", concept: "#8b5cf6", event: "#ec4899", document: "#64748b",
};

/** A small force-directed layout (repulsion + springs, 300 steps computed once) drawn as SVG; hover shows relations. */
export function ForceGraph({ nodes, edges, height = 520 }: { nodes: GNode[]; edges: GEdge[]; height?: number }) {
  const [hover, setHover] = useState<string | null>(null);
  const pos = useMemo(() => layout(nodes, edges), [nodes, edges]);
  const near = new Set(hover ? edges.filter((e) => e.from === hover || e.to === hover).flatMap((e) => [e.from, e.to]) : []);
  if (nodes.length === 0) return null;
  return (
    <svg viewBox="-520 -300 1040 600" className="w-full rounded-md bg-surface-2" style={{ height }} role="img" aria-label="knowledge graph">
      {edges.map((e, i) => {
        const a = pos.get(e.from), b = pos.get(e.to);
        if (!a || !b) return null;
        const on = hover === e.from || hover === e.to;
        return (
          <g key={i} opacity={hover && !on ? 0.15 : 0.8}>
            <line x1={a.x} y1={a.y} x2={b.x} y2={b.y} stroke="currentColor" className="text-fg-subtle" strokeWidth={on ? 1.8 : 0.8} />
            {on && <text x={(a.x + b.x) / 2} y={(a.y + b.y) / 2} fontSize={10} textAnchor="middle" className="fill-fg">{e.type}</text>}
          </g>
        );
      })}
      {nodes.map((n) => {
        const p = pos.get(n.key)!;
        const dim = hover && hover !== n.key && !near.has(n.key);
        return (
          <g key={n.key} transform={`translate(${p.x},${p.y})`} opacity={dim ? 0.25 : 1} onMouseEnter={() => setHover(n.key)} onMouseLeave={() => setHover(null)} className="cursor-default">
            <circle r={7} fill={colours[n.type] ?? "#94a3b8"} />
            <text x={10} y={4} fontSize={11} className="fill-fg">{n.name}</text>
          </g>
        );
      })}
    </svg>
  );
}

function layout(nodes: GNode[], edges: GEdge[]): Map<string, P> {
  const pos = new Map<string, P>(nodes.map((n, i) => {
    const a = (i / Math.max(1, nodes.length)) * Math.PI * 2;
    return [n.key, { x: Math.cos(a) * 200, y: Math.sin(a) * 150, vx: 0, vy: 0 }];
  }));
  const list = [...pos.values()];
  for (let step = 0; step < 300; step++) {
    for (let i = 0; i < list.length; i++)
      for (let j = i + 1; j < list.length; j++) {
        const a = list[i], b = list[j];
        const dx = a.x - b.x, dy = a.y - b.y, d2 = Math.max(dx * dx + dy * dy, 25), f = 2200 / d2;
        a.vx += dx * f / 40; a.vy += dy * f / 40; b.vx -= dx * f / 40; b.vy -= dy * f / 40;
      }
    for (const e of edges) {
      const a = pos.get(e.from), b = pos.get(e.to);
      if (!a || !b) continue;
      const dx = b.x - a.x, dy = b.y - a.y, d = Math.sqrt(dx * dx + dy * dy) || 1, f = (d - 90) / d * 0.05;
      a.vx += dx * f; a.vy += dy * f; b.vx -= dx * f; b.vy -= dy * f;
    }
    for (const p of list) { p.vx -= p.x * 0.004; p.vy -= p.y * 0.004; p.x += p.vx; p.y += p.vy; p.vx *= 0.6; p.vy *= 0.6; }
  }
  for (const p of list) { p.x = Math.max(-480, Math.min(420, p.x)); p.y = Math.max(-280, Math.min(280, p.y)); }
  return pos;
}
