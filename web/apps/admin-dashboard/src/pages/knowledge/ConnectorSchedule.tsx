import { useEffect, useState } from "react";
import { useQuery } from "@tanstack/react-query";
import { api, errorMessage } from "@copilot/client";
import { cx, Field, t, useWorkspaceId } from "@copilot/ui";
import { commonZones, zoneTime } from "./ConnectorFormat";

const presets = [
  { cron: "", label: () => t("Thủ công") },
  { cron: "0 * * * *", label: () => t("Mỗi giờ") },
  { cron: "0 2 * * *", label: () => t("Hằng ngày 2:00") },
];

function useDebounced<T>(value: T, ms: number): T {
  const [current, setCurrent] = useState(value);
  useEffect(() => {
    const timer = setTimeout(() => setCurrent(value), ms);
    return () => clearTimeout(timer);
  }, [value, ms]);
  return current;
}

export function ConnectorSchedule({ cron, timezone, kind, scope, disabled, onChange }: {
  cron: string; timezone: string; kind: string; scope: string; disabled: boolean; onChange: (cron: string, timezone: string) => void;
}) {
  const ws = useWorkspaceId();
  const wanted = useDebounced({ cron: cron.trim(), timezone: timezone.trim() }, 400);
  const preview = useQuery({
    queryKey: ["kb-connector-schedule", ws, wanted.cron, wanted.timezone],
    queryFn: () => api.knowledge.testConnector({
      scheduleOnly: true,
      connector: { workspaceId: ws, kind, scope, cron: wanted.cron, timezone: wanted.timezone },
    }),
    enabled: !disabled && wanted.cron !== "" && wanted.timezone !== "",
    retry: false,
    staleTime: 60_000,
  });
  const settled = wanted.cron === cron.trim() && wanted.timezone === timezone.trim();
  return (
    <div className="space-y-2 rounded-md border border-line p-3">
      <div className="text-sm font-medium">{t("Lịch đồng bộ")}</div>
      {disabled ? <p className="text-xs text-fg-muted">{t("Connector API đẩy không có lịch; tài liệu đến khi hệ thống của bạn gọi API.")}</p> : (
        <>
          <div className="flex flex-wrap gap-1.5">
            {presets.map((p) => (
              <button key={p.cron || "manual"} type="button" onClick={() => onChange(p.cron, timezone)}
                className={cx("rounded-md border px-2 py-0.5 text-xs", cron.trim() === p.cron ? "border-primary text-fg" : "border-line text-fg-muted hover:text-fg")}>{p.label()}</button>
            ))}
          </div>
          <div className="grid gap-2 sm:grid-cols-2">
            <Field label={t("Biểu thức cron (5 trường)")}>
              <input className="input mono" placeholder="0 2 * * 1-5" value={cron} onChange={(e) => onChange(e.target.value, timezone)} />
            </Field>
            <Field label={t("Múi giờ")}>
              <input className="input mono" list="kb-connector-zones" value={timezone} onChange={(e) => onChange(cron, e.target.value)} />
            </Field>
          </div>
          <datalist id="kb-connector-zones">{commonZones.map((z) => <option key={z} value={z} />)}</datalist>
          {cron.trim() === "" ? <p className="text-xs text-fg-muted">{t("Để trống = chỉ chạy khi bấm Đồng bộ ngay.")}</p> : (
            <div className="text-xs">
              {!settled || preview.isFetching ? <span className="text-fg-muted">{t("Đang tính lịch…")}</span>
                : preview.error ? <span className="break-words text-danger">{errorMessage(preview.error)}</span>
                : preview.data && !preview.data.ok ? <span className="break-words text-danger">{preview.data.message}</span>
                : preview.data ? (
                  <div className="space-y-0.5">
                    <div className="text-fg-muted">{t("3 lần chạy kế ({zone})", { zone: wanted.timezone })}</div>
                    <ul className="tabular-nums">{preview.data.nextRuns.slice(0, 3).map((r, i) => <li key={i}>{zoneTime(r, wanted.timezone)}</li>)}</ul>
                  </div>
                ) : null}
            </div>
          )}
        </>
      )}
    </div>
  );
}
