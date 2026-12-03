import type { BurnupPoint } from "@copilot/client";
import { Empty, t } from "@copilot/ui";

const W = 720;
const H = 240;
const PAD = { l: 36, r: 12, t: 12, b: 28 };

function path(points: BurnupPoint[], pick: (p: BurnupPoint) => number, x: (i: number) => number, y: (v: number) => number): string {
  return points.map((p, i) => `${i === 0 ? "M" : "L"}${x(i).toFixed(1)},${y(pick(p)).toFixed(1)}`).join(" ");
}

export function InsightsBurnup({ points }: { points: BurnupPoint[] }) {
  if (points.length === 0) return <Empty>{t("Chưa có dữ liệu burn-up.")}</Empty>;
  const max = Math.max(1, ...points.map((p) => p.scope));
  const span = Math.max(1, points.length - 1);
  const x = (i: number) => PAD.l + (i * (W - PAD.l - PAD.r)) / span;
  const y = (v: number) => H - PAD.b - (v * (H - PAD.t - PAD.b)) / max;
  const ticks = [0, Math.round(max / 2), max];
  const labels = points.length === 1 ? [0] : [0, Math.floor(span / 2), span];
  return (
    <div>
      <svg viewBox={`0 0 ${W} ${H}`} className="h-auto w-full" role="img" aria-label={t("Biểu đồ burn-up")}>
        {ticks.map((v) => (
          <g key={v}>
            <line x1={PAD.l} x2={W - PAD.r} y1={y(v)} y2={y(v)} className="stroke-line" strokeWidth={1} />
            <text x={PAD.l - 6} y={y(v) + 4} textAnchor="end" className="fill-fg-subtle text-[10px]">{v}</text>
          </g>
        ))}
        {labels.map((i) => <text key={i} x={x(i)} y={H - 8} textAnchor="middle" className="fill-fg-subtle text-[10px]">{points[i].day}</text>)}
        <path d={path(points, (p) => p.scope, x, y)} fill="none" className="stroke-fg-muted" strokeWidth={2} strokeDasharray="4 3" />
        <path d={path(points, (p) => p.done, x, y)} fill="none" className="stroke-primary" strokeWidth={2.5} />
      </svg>
      <div className="mt-1 flex gap-4 text-xs text-fg-muted">
        <span className="flex items-center gap-1"><span className="inline-block h-0.5 w-4 bg-fg-muted" />{t("Phạm vi")}</span>
        <span className="flex items-center gap-1"><span className="inline-block h-0.5 w-4 bg-primary" />{t("Đã xong")}</span>
      </div>
    </div>
  );
}
