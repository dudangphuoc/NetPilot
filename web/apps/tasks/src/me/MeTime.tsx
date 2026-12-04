import { useState } from "react";
import { useQuery } from "@tanstack/react-query";
import { Link } from "@tanstack/react-router";
import { timestampDate, timestampFromDate } from "@bufbuild/protobuf/wkt";
import { ChevronLeft, ChevronRight } from "lucide-react";
import { api, errorMessage, type MyWorklog } from "@copilot/client";
import { Card, cx, Empty, ErrorBox, locale, Skeleton, t } from "@copilot/ui";

const dayMs = 86_400_000;

function weekStart(offset: number): Date {
  const now = new Date();
  const start = new Date(now.getFullYear(), now.getMonth(), now.getDate());
  start.setDate(start.getDate() - ((start.getDay() + 6) % 7) + offset * 7);
  return start;
}

function hours(seconds: number): string {
  if (seconds === 0) return "";
  const h = seconds / 3600;
  return `${h.toLocaleString(locale(), { maximumFractionDigits: 2 })}h`;
}

function dayIndex(w: MyWorklog, start: Date): number {
  return w.startedAt ? Math.floor((timestampDate(w.startedAt).getTime() - start.getTime()) / dayMs) : -1;
}

export function MeTime() {
  const [offset, setOffset] = useState(0);
  const start = weekStart(offset);
  const end = new Date(start.getTime() + 7 * dayMs);
  const days = Array.from({ length: 7 }, (_, i) => new Date(start.getTime() + i * dayMs));
  const list = useQuery({
    queryKey: ["my-worklogs", start.toISOString()],
    queryFn: () => api.tasksPortfolio.listMyWorklogs({ from: timestampFromDate(start), to: timestampFromDate(end) }),
  });
  const logs = list.data?.worklogs ?? [];
  const tasks = new Map<string, { projectId: string; key: string; title: string; perDay: number[] }>();
  for (const w of logs) {
    const row = tasks.get(w.itemId) ?? { projectId: w.projectId, key: w.itemKey, title: w.itemTitle, perDay: Array(7).fill(0) };
    const d = dayIndex(w, start);
    if (d >= 0 && d < 7) row.perDay[d] += w.seconds;
    tasks.set(w.itemId, row);
  }
  const totals = days.map((_, d) => [...tasks.values()].reduce((s, r) => s + r.perDay[d], 0));
  const total = totals.reduce((a, b) => a + b, 0);
  const fmt = (d: Date) => d.toLocaleDateString(locale(), { weekday: "short", day: "numeric", month: "numeric" });
  const actions = (
    <div className="flex items-center gap-1">
      <button type="button" className="btn-ghost h-8" onClick={() => setOffset(offset - 1)} aria-label={t("Tuần trước")} title={t("Tuần trước")}><ChevronLeft size={14} /></button>
      <button type="button" className="btn-ghost h-8" disabled={offset === 0} onClick={() => setOffset(0)}>{t("Tuần này")}</button>
      <button type="button" className="btn-ghost h-8" onClick={() => setOffset(offset + 1)} aria-label={t("Tuần sau")} title={t("Tuần sau")}><ChevronRight size={14} /></button>
    </div>
  );
  return (
    <Card title={`${start.toLocaleDateString(locale())} – ${new Date(end.getTime() - dayMs).toLocaleDateString(locale())} · ${hours(total) || "0h"}`} actions={actions}>
      <ErrorBox error={list.error ? errorMessage(list.error) : null} />
      {list.isLoading ? <Skeleton rows={4} /> : tasks.size === 0 ? <Empty>{t("Bạn chưa ghi thời gian trong tuần này.")}</Empty> : (
        <div className="overflow-x-auto">
          <table className="w-full text-sm">
            <thead>
              <tr className="text-xs text-fg-subtle">
                <th className="py-1 text-left font-normal">{t("Task")}</th>
                {days.map((d) => <th key={d.getTime()} className="px-2 py-1 text-right font-normal">{fmt(d)}</th>)}
                <th className="px-2 py-1 text-right font-normal">{t("Tổng")}</th>
              </tr>
            </thead>
            <tbody className="divide-y divide-line">
              {[...tasks].map(([id, r]) => (
                <tr key={id}>
                  <td className="py-1.5">
                    <Link to="/p/$projectId/i/$itemId" params={{ projectId: r.projectId, itemId: id }} className="flex min-w-0 items-center gap-2 hover:underline">
                      <span className="mono text-xs text-fg-subtle">{r.key}</span><span className="truncate">{r.title}</span>
                    </Link>
                  </td>
                  {r.perDay.map((s, d) => <td key={d} className="px-2 text-right tabular-nums">{hours(s)}</td>)}
                  <td className="px-2 text-right font-medium tabular-nums">{hours(r.perDay.reduce((a, b) => a + b, 0))}</td>
                </tr>
              ))}
              <tr className="font-medium">
                <td className="py-1.5">{t("Tổng")}</td>
                {totals.map((s, d) => <td key={d} className={cx("px-2 text-right tabular-nums", s > 8 * 3600 && "text-danger")}>{hours(s)}</td>)}
                <td className="px-2 text-right tabular-nums">{hours(total)}</td>
              </tr>
            </tbody>
          </table>
        </div>
      )}
    </Card>
  );
}
