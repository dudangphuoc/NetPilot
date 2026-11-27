import { useEffect, useRef } from "react";
import { useQuery } from "@tanstack/react-query";
import { Activity } from "lucide-react";
import { api, type GetPublicStatusResponse } from "@copilot/client";
import { cx, locale, t } from "@copilot/ui";
import { countUp } from "./motion";

/** Public status (OpsService.GetPublicStatus): aggregates of the last 24 h, cached a minute on the server. */
export function usePublicStatus() {
  return useQuery({ queryKey: ["public-status"], queryFn: () => api.ops.getPublicStatus({}), refetchInterval: 60_000 });
}

/** A very small slice of DevTools monitoring for visitors: is the system up, and how busy it was in 24 h. */
export function Status() {
  const q = usePublicStatus();
  const s = q.data;
  const up = !!s?.operational && !q.isError;
  const bars = s?.runsByHour.length ? s.runsByHour : Array.from({ length: 24 }, () => 0);
  const max = Math.max(1, ...bars);
  return (
    <div className="lcard lcard-glow p-5 sm:p-7" data-rise>
      <div className="mb-6 flex flex-wrap items-center gap-3">
        <span className="grid size-9 place-items-center rounded-xl bg-primary/15 text-primary"><Activity size={18} /></span>
        <span className="font-medium">{t("Trạng thái hệ thống")}</span>
        <span className={cx("ml-auto inline-flex items-center gap-2 rounded-full px-3 py-1 text-xs font-medium", up ? "bg-emerald-500/15 text-emerald-400" : "bg-rose-500/15 text-rose-400")}>
          <span className={cx("size-2 rounded-full bg-current", up && "pulse-dot")} />
          {q.isLoading ? t("Đang kiểm tra…") : up ? t("Hoạt động bình thường") : t("Đang gián đoạn")}
        </span>
      </div>
      <div className="grid grid-cols-2 gap-3 sm:grid-cols-3 lg:grid-cols-6" data-stagger>
        <Tile label={t("Lượt chạy 24 giờ")} value={s ? Number(s.runs24h) : undefined} />
        <Tile label={t("Lời gọi công cụ 24 giờ")} value={s ? Number(s.toolCalls24h) : undefined} />
        <Tile label={t("Người dùng hoạt động")} value={s ? Number(s.activeUsers24h) : undefined} />
        <Tile label={t("Phiên MCP 24 giờ")} value={s ? Number(s.mcpSessions24h) : undefined} />
        <Tile label={t("Thời gian chạy trung vị")} text={s ? duration(Number(s.medianRunMs24h)) : "—"} />
        <Tile label={t("Thời gian hoạt động")} text={s ? uptime(Number(s.uptimeSeconds)) : "—"} />
      </div>
      <div className="mt-6">
        <div className="mb-2 flex justify-between text-xs text-fg-subtle"><span>{t("Lượt chạy mỗi giờ")}</span><span>{t("24 giờ qua → bây giờ")}</span></div>
        <div className="flex h-20 items-end gap-1" role="img" aria-label={t("Lượt chạy mỗi giờ trong 24 giờ qua")} data-bars>
          {bars.map((v, i) => (
            <div key={i} title={String(v)} className="flex-1 rounded-t bg-gradient-to-t from-violet-700 to-violet-400" style={{ height: `${Math.max(4, (v / max) * 100)}%`, opacity: v ? 1 : 0.25 }} />
          ))}
        </div>
      </div>
    </div>
  );
}

function Tile({ label, value, text }: { label: string; value?: number; text?: string }) {
  const el = useRef<HTMLDivElement>(null);
  useEffect(() => (el.current && value !== undefined ? countUp(el.current, value, (n) => Math.round(n).toLocaleString(locale())) : undefined), [value]);
  return (
    <div className="rounded-2xl border border-line bg-bg/40 p-4">
      <div ref={el} className="text-2xl font-medium tabular-nums">{text ?? "—"}</div>
      <div className="mt-1 text-xs text-fg-muted">{label}</div>
    </div>
  );
}

/** Median run time for display ("—" when no run finished yet). */
export function duration(ms: number) { return ms <= 0 ? "—" : ms < 1000 ? `${ms} ms` : `${(ms / 1000).toFixed(1)} s`; }

function uptime(sec: number) {
  if (sec < 3600) return t("{n} phút", { n: Math.floor(sec / 60) });
  if (sec < 86400) return t("{n} giờ", { n: Math.floor(sec / 3600) });
  return t("{n} ngày", { n: Math.floor(sec / 86400) });
}

export type PublicStatus = GetPublicStatusResponse;
