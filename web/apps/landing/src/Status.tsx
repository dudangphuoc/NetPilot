import { useQuery } from "@tanstack/react-query";
import { Activity } from "lucide-react";
import { api } from "@copilot/client";
import { cx, locale, t } from "@copilot/ui";

/** A very small slice of DevTools monitoring for visitors: is the system up, and how busy was it in 24 h. Public
 * aggregates only (OpsService.GetPublicStatus, cached a minute on the server). */
export function Status() {
  const q = useQuery({ queryKey: ["public-status"], queryFn: () => api.ops.getPublicStatus({}), refetchInterval: 60_000 });
  const s = q.data;
  const up = !!s?.operational && !q.isError;
  const n = (v: bigint | number | undefined) => Number(v ?? 0).toLocaleString(locale());
  const tiles = [
    { label: t("Lượt chạy 24 giờ"), value: n(s?.runs24h) },
    { label: t("Lời gọi công cụ 24 giờ"), value: n(s?.toolCalls24h) },
    { label: t("Người dùng hoạt động"), value: n(s?.activeUsers24h) },
    { label: t("Phiên MCP 24 giờ"), value: n(s?.mcpSessions24h) },
    { label: t("Thời gian chạy trung vị"), value: s ? seconds(Number(s.medianRunMs24h)) : "—" },
    { label: t("Thời gian hoạt động"), value: s ? uptime(Number(s.uptimeSeconds)) : "—" },
  ];
  const bars = s?.runsByHour ?? [];
  const max = Math.max(1, ...bars);
  return (
    <div className="rounded-2xl border border-line bg-surface/60 p-5 backdrop-blur sm:p-6">
      <div className="mb-5 flex flex-wrap items-center gap-3">
        <Activity size={18} className="text-primary" />
        <span className="font-semibold">{t("Trạng thái hệ thống")}</span>
        <span className={cx("ml-auto inline-flex items-center gap-2 rounded-full px-3 py-1 text-xs font-medium", up ? "bg-success/15 text-success" : "bg-danger/15 text-danger")}>
          <span className={cx("size-2 rounded-full bg-current", up && "pulse-dot")} />
          {q.isLoading ? t("Đang kiểm tra…") : up ? t("Hoạt động bình thường") : t("Đang gián đoạn")}
        </span>
      </div>
      <div className="grid grid-cols-2 gap-3 sm:grid-cols-3 lg:grid-cols-6">
        {tiles.map((x) => (
          <div key={x.label} className="rounded-xl border border-line bg-bg/50 p-3">
            <div className="text-xl font-semibold tabular-nums">{x.value}</div>
            <div className="mt-1 text-xs text-fg-muted">{x.label}</div>
          </div>
        ))}
      </div>
      <div className="mt-5">
        <div className="mb-2 flex justify-between text-xs text-fg-subtle"><span>{t("Lượt chạy mỗi giờ")}</span><span>{t("24 giờ qua → bây giờ")}</span></div>
        <div className="flex h-16 items-end gap-1" role="img" aria-label={t("Lượt chạy mỗi giờ trong 24 giờ qua")}>
          {(bars.length ? bars : Array.from({ length: 24 }, () => 0)).map((v, i) => (
            <div key={i} title={String(v)} className="flex-1 rounded-sm bg-primary/70 transition-all" style={{ height: `${Math.max(4, (v / max) * 100)}%`, opacity: v ? 1 : 0.25 }} />
          ))}
        </div>
      </div>
    </div>
  );
}

function seconds(ms: number) { return ms <= 0 ? "—" : ms < 1000 ? `${ms} ms` : `${(ms / 1000).toFixed(1)} s`; }

function uptime(sec: number) {
  if (sec < 3600) return `${Math.floor(sec / 60)} ${t("phút")}`;
  if (sec < 86400) return `${Math.floor(sec / 3600)} ${t("giờ")}`;
  return `${Math.floor(sec / 86400)} ${t("ngày")}`;
}
