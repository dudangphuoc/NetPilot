import { useState } from "react";
import { useMutation, useQuery } from "@tanstack/react-query";
import { FileDown, FileSpreadsheet } from "lucide-react";
import { api, errorMessage, type BreakdownRow, type BurnupPoint, type IterationProgress } from "@copilot/client";
import { Card, Empty, ErrorBox, Field, PageHeader, Skeleton, t } from "@copilot/ui";
import { useProject } from "./ProjectScope";
import { InsightsBurnup } from "./InsightsBurnup";
import { ReportExportDialog } from "./ReportExportDialog";

const groupable = new Set(["status", "single_select", "iteration", "builtin"]);

export function InsightsPage() {
  const project = useProject();
  const [from, setFrom] = useState("");
  const [to, setTo] = useState("");
  const [groupBy, setGroupBy] = useState("status");
  const [exporting, setExporting] = useState(false);
  const burnup = useQuery({ queryKey: ["insights-burnup", project.id, from, to], queryFn: () => api.tasks.getProjectBurnup({ projectId: project.id, from, to }) });
  const iterations = useQuery({ queryKey: ["insights-iterations", project.id], queryFn: () => api.tasks.getIterationProgress({ projectId: project.id }) });
  const breakdown = useQuery({ queryKey: ["insights-breakdown", project.id, groupBy], queryFn: () => api.tasks.getProjectBreakdown({ projectId: project.id, groupBy }) });
  const fields = useQuery({ queryKey: ["project-fields", project.id], queryFn: () => api.tasks.listProjectFields({ projectId: project.id }) });
  const options = (fields.data?.fields ?? []).filter((f) => groupable.has(f.kind) && (f.kind !== "builtin" || f.name === "Assignees"));
  return (
    <div className="min-h-0 flex-1 overflow-y-auto p-4">
      <PageHeader title={t("Insights")} actions={<button className="btn-ghost" onClick={() => setExporting(true)}><FileDown size={14} />{t("Xuất PDF")}</button>}>
        {t("Burn-up, tiến độ iteration và phân bổ item của {name}.", { name: project.name })}
      </PageHeader>
      <div className="space-y-4">
        <Card title={t("Burn-up")} actions={<CsvButton kind="burnup" extra={{ from, to }} />}>
          <div className="mb-3 flex flex-wrap gap-3">
            <Field label={t("Từ ngày")}><input className="input" type="date" value={from} onChange={(e) => setFrom(e.target.value)} /></Field>
            <Field label={t("Đến ngày")}><input className="input" type="date" value={to} onChange={(e) => setTo(e.target.value)} /></Field>
          </div>
          <ErrorBox error={burnup.error ? errorMessage(burnup.error) : null} />
          {burnup.isLoading ? <Skeleton rows={6} /> : <InsightsBurnup points={burnup.data?.points ?? []} />}
          <BurnupSummary points={burnup.data?.points ?? []} />
        </Card>
        <Card title={t("Tiến độ iteration")} actions={<CsvButton kind="iterations" extra={{}} />}>
          <ErrorBox error={iterations.error ? errorMessage(iterations.error) : null} />
          {iterations.isLoading ? <Skeleton rows={3} /> : <Iterations rows={iterations.data?.iterations ?? []} />}
        </Card>
        <Card title={t("Phân bổ")} actions={<CsvButton kind="breakdown" extra={{ groupBy }} />}>
          <div className="mb-3 max-w-xs">
            <Field label={t("Nhóm theo")}>
              <select className="input" value={groupBy} onChange={(e) => setGroupBy(e.target.value)}>
                <option value="status">{t("Trạng thái")}</option>
                <option value="assignee">{t("Người được giao")}</option>
                {options.map((f) => <option key={f.id} value={f.id}>{f.name}</option>)}
              </select>
            </Field>
          </div>
          <ErrorBox error={breakdown.error ? errorMessage(breakdown.error) : null} />
          {breakdown.isLoading ? <Skeleton rows={4} /> : <Breakdown rows={breakdown.data?.rows ?? []} />}
        </Card>
      </div>
      {exporting && <ReportExportDialog onClose={() => setExporting(false)} />}
    </div>
  );
}

function BurnupSummary({ points }: { points: BurnupPoint[] }) {
  const last = points.at(-1);
  if (!last) return null;
  const pct = last.scope > 0 ? Math.round((last.done * 100) / last.scope) : 0;
  return <div className="mt-2 text-xs text-fg-muted">{t("Ngày {day}: xong {done}/{scope} item ({pct}%)", { day: last.day, done: last.done, scope: last.scope, pct })}</div>;
}

function Bar({ todo, progress, done, total }: { todo: number; progress: number; done: number; total: number }) {
  const w = (n: number) => `${total > 0 ? (n * 100) / total : 0}%`;
  return (
    <div className="flex h-2 w-full overflow-hidden rounded-full bg-surface-2" title={t("Chưa làm {a} · Đang làm {b} · Xong {c}", { a: todo, b: progress, c: done })}>
      <div className="bg-success" style={{ width: w(done) }} />
      <div className="bg-primary" style={{ width: w(progress) }} />
    </div>
  );
}

function Iterations({ rows }: { rows: IterationProgress[] }) {
  if (rows.length === 0) return <Empty>{t("Project chưa có iteration.")}</Empty>;
  return (
    <div className="space-y-3">
      {rows.map((r) => (
        <div key={r.id} className="space-y-1 text-sm">
          <div className="flex flex-wrap items-center gap-2">
            <span className="min-w-0 flex-1 truncate font-medium">{r.name}</span>
            <span className="mono text-xs text-fg-subtle">{r.startsOn} → {r.endsOn}</span>
            <span className="text-xs text-fg-muted">{t("{done}/{total} xong", { done: r.done, total: r.total })}</span>
          </div>
          <Bar todo={r.todo} progress={r.inProgress} done={r.done} total={r.total} />
        </div>
      ))}
    </div>
  );
}

function Breakdown({ rows }: { rows: BreakdownRow[] }) {
  if (rows.length === 0) return <Empty>{t("Chưa có item.")}</Empty>;
  return (
    <table className="w-full text-sm">
      <thead className="text-left text-xs text-fg-subtle">
        <tr><th className="py-1">{t("Nhóm")}</th><th className="w-1/2 py-1" /><th className="py-1 text-right">{t("Chưa làm")}</th><th className="py-1 text-right">{t("Đang làm")}</th><th className="py-1 text-right">{t("Xong")}</th><th className="py-1 text-right">{t("Tổng")}</th></tr>
      </thead>
      <tbody>
        {rows.map((r) => (
          <tr key={r.key} className="border-t border-line">
            <td className="py-1.5 pr-2">{r.key ? r.label || r.key : <span className="text-fg-subtle">{t("(trống)")}</span>}</td>
            <td className="py-1.5 pr-2"><Bar todo={r.todo} progress={r.inProgress} done={r.done} total={r.total} /></td>
            <td className="mono py-1.5 text-right">{r.todo}</td>
            <td className="mono py-1.5 text-right">{r.inProgress}</td>
            <td className="mono py-1.5 text-right">{r.done}</td>
            <td className="mono py-1.5 text-right">{r.total}</td>
          </tr>
        ))}
      </tbody>
    </table>
  );
}

function CsvButton({ kind, extra }: { kind: string; extra: { from?: string; to?: string; groupBy?: string } }) {
  const project = useProject();
  const exportCsv = useMutation({
    mutationFn: () => api.tasks.exportProjectInsightsCsv({ projectId: project.id, kind, ...extra }),
    onSuccess: (r) => {
      const url = URL.createObjectURL(new Blob([r.content.slice()],{ type: "text/csv;charset=utf-8" }));
      const a = document.createElement("a");
      a.href = url;
      a.download = r.name || `${project.key}-${kind}.csv`;
      a.click();
      URL.revokeObjectURL(url);
    },
  });
  return (
    <span className="flex items-center gap-2">
      {exportCsv.error && <span className="text-xs text-danger">{errorMessage(exportCsv.error)}</span>}
      <button className="btn-ghost" disabled={exportCsv.isPending} onClick={() => exportCsv.mutate()}><FileSpreadsheet size={14} />{t("Xuất CSV")}</button>
    </span>
  );
}
