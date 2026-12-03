import { useState } from "react";
import { useMutation, useQuery } from "@tanstack/react-query";
import { Download, FileDown, FileSpreadsheet } from "lucide-react";
import { api, errorMessage, type PortfolioPerformanceRow } from "@copilot/client";
import { Card, Empty, ErrorBox, PageHeader, Skeleton, t } from "@copilot/ui";
import { downloadBytes, usePortfolioProjects } from "./portfolio";
import { Segmented } from "./Segmented";

type Group = "person" | "team";
type Period = "week" | "sprint";

const control = "input h-8 w-auto py-0";

function hours(v: number) {
  return v > 0 ? v.toFixed(1) : "–";
}

function rate(row: PortfolioPerformanceRow) {
  return row.onTimeSample > 0 ? `${(row.onTimeRate * 100).toFixed(0)}%` : "–";
}

export function PerformancePage() {
  const { projects } = usePortfolioProjects();
  const [group, setGroup] = useState<Group>("person");
  const [period, setPeriod] = useState<Period>("week");
  const [from, setFrom] = useState("");
  const [to, setTo] = useState("");
  const [projectId, setProjectId] = useState("");
  const filter = { group, period, from, to, projectIds: projectId ? [projectId] : [] };
  const data = useQuery({ queryKey: ["portfolio-performance", filter], queryFn: () => api.tasksPortfolio.getPortfolioPerformance(filter) });
  const csv = useMutation({
    mutationFn: () => api.tasksPortfolio.exportPortfolioPerformanceCsv({ filter }),
    onSuccess: (r) => downloadBytes(r.fileName, r.content, "text/csv"),
  });
  const pdf = useMutation({ mutationFn: () => api.tasksPortfolio.exportPortfolioPerformancePdf({ filter }) });
  const rows = data.data?.rows ?? [];
  const blockers = data.data?.blockers ?? [];
  const error = data.error ?? csv.error ?? pdf.error;
  const actions = <>
    <button className="btn-ghost" disabled={csv.isPending} onClick={() => csv.mutate()}><FileSpreadsheet size={14} />CSV</button>
    <button className="btn-ghost" disabled={pdf.isPending} onClick={() => pdf.mutate()}><FileDown size={14} />{pdf.isPending ? t("Đang xuất…") : "PDF"}</button>
    {pdf.data && <a className="btn-ghost" href={`/files/${pdf.data.fileId}`} target="_blank" rel="noopener noreferrer"><Download size={14} />{pdf.data.fileName}</a>}
  </>;
  return (
    <div className="min-h-0 flex-1 overflow-y-auto p-4">
      <div className="flex flex-col gap-4">
        <PageHeader title={t("Hiệu suất")} actions={actions}>
          {t("Tính từ lịch sử task, tối đa 26 tuần. Cycle time tính từ lần đầu rời Todo tới khi đóng; đúng hạn so với Commitment gốc; QA rework gồm mở lại và vòng yêu cầu sửa PR.")}
        </PageHeader>
        <div className="flex flex-wrap items-center gap-2">
          <Segmented label={t("Nhóm theo")} value={group} onChange={setGroup} options={[{ key: "person", label: t("Người") }, { key: "team", label: t("Nhóm") }]} />
          <Segmented label={t("Kỳ")} value={period} onChange={setPeriod} options={[{ key: "week", label: t("Tuần") }, { key: "sprint", label: t("Sprint") }]} />
          <input className={control} type="date" value={from} onChange={(e) => setFrom(e.target.value)} aria-label={t("Từ ngày")} title={t("Từ ngày")} />
          <input className={control} type="date" value={to} onChange={(e) => setTo(e.target.value)} aria-label={t("Đến ngày")} title={t("Đến ngày")} />
          <select className={control} value={projectId} onChange={(e) => setProjectId(e.target.value)} aria-label={t("Project")}>
            <option value="">{t("Mọi project")}</option>
            {projects.map((p) => <option key={p.projectId} value={p.projectId}>{p.key} · {p.name}</option>)}
          </select>
          {data.data && <span className="text-xs text-fg-subtle">{data.data.from} → {data.data.to}</span>}
        </div>
        <ErrorBox error={error ? errorMessage(error) : null} />
        {data.isLoading ? <Skeleton rows={6} /> : rows.length === 0 ? <Empty>{t("Chưa có số liệu.")}</Empty> : (
          <div className="overflow-x-auto rounded-lg border border-line">
            <table className="w-full text-sm">
              <thead className="bg-surface-2 text-xs text-fg-muted">
                <tr>
                  <th className="px-3 py-2 text-left">{group === "person" ? t("Người") : t("Nhóm")}</th>
                  <th className="px-3 py-2 text-left">{t("Kỳ")}</th>
                  <th className="px-3 py-2 text-right">Throughput</th>
                  <th className="px-3 py-2 text-right">{t("Cycle time trung vị (giờ)")}</th>
                  <th className="px-3 py-2 text-right">{t("Tỉ lệ đúng hạn")}</th>
                  <th className="px-3 py-2 text-right">QA rework</th>
                </tr>
              </thead>
              <tbody>
                {rows.map((r) => (
                  <tr key={`${r.groupKey}:${r.periodKey}`} className="border-t border-line">
                    <td className="px-3 py-1.5">{r.groupName || "—"}</td>
                    <td className="mono px-3 py-1.5">{r.periodKey}</td>
                    <td className="mono px-3 py-1.5 text-right">{r.throughput}</td>
                    <td className="mono px-3 py-1.5 text-right">{hours(r.cycleTimeMedianHours)}</td>
                    <td className="mono px-3 py-1.5 text-right">{rate(r)} <span className="text-xs text-fg-subtle" title={t("Cỡ mẫu")}>n={r.onTimeSample}</span></td>
                    <td className="mono px-3 py-1.5 text-right">{r.qaRework}</td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        )}
        {blockers.length > 0 && (
          <Card title={t("Blocker")}>
            <table className="w-full text-sm">
              <thead className="text-xs text-fg-muted">
                <tr><th className="py-1.5 text-left">{group === "person" ? t("Người") : t("Nhóm")}</th><th className="py-1.5 text-right">{t("Task bị chặn")}</th><th className="py-1.5 text-right">{t("Tuổi trung vị (ngày)")}</th></tr>
              </thead>
              <tbody>
                {blockers.map((b) => (
                  <tr key={b.groupKey} className="border-t border-line">
                    <td className="py-1.5">{b.groupName || "—"}</td>
                    <td className="mono py-1.5 text-right">{b.openBlocked}</td>
                    <td className="mono py-1.5 text-right">{b.medianAgeDays.toFixed(1)}</td>
                  </tr>
                ))}
              </tbody>
            </table>
          </Card>
        )}
      </div>
    </div>
  );
}
