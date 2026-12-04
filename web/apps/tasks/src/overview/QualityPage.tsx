import { useState } from "react";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { Download, FileDown, RefreshCw } from "lucide-react";
import { api, errorMessage, type TaskQualitySnapshot } from "@copilot/client";
import { Empty, ErrorBox, Field, InfoTip, PageHeader, Skeleton, t, useWorkspaceId } from "@copilot/ui";
import { usePeople } from "../taskData";
import { useProjectCan } from "../projectCan";
import { ProjectScope } from "../ProjectScope";
import { usePortfolioProjects } from "./portfolio";

const METRICS = ["done_count", "cycle_time_median_hours", "on_time_rate", "reopen_rate", "changes_requested_rounds_avg"] as const;

function metricLabel(metric: string): string {
  switch (metric) {
    case "done_count": return t("Task hoàn thành");
    case "cycle_time_median_hours": return t("Cycle time trung vị (giờ)");
    case "on_time_rate": return t("Tỉ lệ đúng hạn");
    case "reopen_rate": return t("Tỉ lệ mở lại");
    case "changes_requested_rounds_avg": return t("Số vòng yêu cầu sửa (TB)");
    default: return metric;
  }
}

function formatValue(metric: string, value: number): string {
  if (metric === "on_time_rate" || metric === "reopen_rate") return `${(value * 100).toFixed(1)}%`;
  if (metric === "done_count") return String(Math.round(value));
  return metric === "cycle_time_median_hours" ? value.toFixed(1) : value.toFixed(2);
}

function monthOf(date: Date, offset = 0): string {
  const d = new Date(Date.UTC(date.getUTCFullYear(), date.getUTCMonth() + offset, 1));
  return `${d.getUTCFullYear()}-${String(d.getUTCMonth() + 1).padStart(2, "0")}`;
}

function pdfLabels(): Record<string, string> {
  const labels: Record<string, string> = { title: t("Thống kê chất lượng task"), person: t("Người"), month: t("Tháng"), empty: t("Chưa có số liệu."), truncated: t("Chỉ hiện các tháng mới nhất; chọn ít tháng hơn hoặc một người để xem phần còn lại.") };
  for (const m of METRICS) labels[m] = metricLabel(m);
  return labels;
}

type Row = { personId: string; month: string; values: Map<string, TaskQualitySnapshot> };

function toRows(snapshots: TaskQualitySnapshot[], name: (id: string) => string): Row[] {
  const rows = new Map<string, Row>();
  for (const s of snapshots) {
    const key = `${s.personId}:${s.month}`;
    const row = rows.get(key) ?? { personId: s.personId, month: s.month, values: new Map() };
    row.values.set(s.metric, s);
    rows.set(key, row);
  }
  return [...rows.values()].sort((a, b) => name(a.personId).localeCompare(name(b.personId)) || a.personId.localeCompare(b.personId) || b.month.localeCompare(a.month));
}

export function QualityPage() {
  const { projects, query } = usePortfolioProjects();
  const [projectId, setProjectId] = useState("");
  const chosen = projectId || projects[0]?.projectId || "";
  const picker = (
    <select className="input h-8 w-auto py-0" value={chosen} onChange={(e) => setProjectId(e.target.value)} aria-label={t("Project")}>
      {projects.map((p) => <option key={p.projectId} value={p.projectId}>{p.key} · {p.name}</option>)}
    </select>
  );
  return (
    <div className="page">
      <div className="page-body">
        <PageHeader title={t("Chất lượng")} actions={projects.length > 0 && picker}>{t("Chỉ số theo người và tháng (UTC), không có điểm tổng. Số nhỏ là cỡ mẫu.")}</PageHeader>
        <ErrorBox error={query.error ? errorMessage(query.error) : null} />
        {query.isLoading ? <Skeleton rows={4} /> : !chosen ? <Empty>{t("Bạn chưa có project nào. Bấm Tạo project để bắt đầu.")}</Empty>
          : <ProjectScope key={chosen} projectId={chosen}><QualityBody /></ProjectScope>}
      </div>
    </div>
  );
}

function QualityBody() {
  const ws = useWorkspaceId();
  const can = useProjectCan();
  const { people, name } = usePeople();
  const [from, setFrom] = useState(() => monthOf(new Date(), -5));
  const [to, setTo] = useState(() => monthOf(new Date()));
  const [personId, setPersonId] = useState("");
  const filter = { workspaceId: ws, personId, fromMonth: from, toMonth: to };
  const list = useQuery({ queryKey: ["task-quality", ws, personId, from, to], queryFn: () => api.tasksQuality.listTaskQuality(filter), enabled: !!ws && !!from && !!to });
  const data = list.data;
  const rows = toRows(data?.snapshots ?? [], name);
  return (
    <div className="flex flex-col gap-4">
      <div className="filter-row">
        <Field label={t("Từ tháng")}><input className="input" type="month" value={from} onChange={(e) => setFrom(e.target.value)} /></Field>
        <Field label={t("Đến tháng")}><input className="input" type="month" value={to} onChange={(e) => setTo(e.target.value)} /></Field>
        {data?.allPeople && (
          <Field label={t("Người")}>
            <select className="input" value={personId} onChange={(e) => setPersonId(e.target.value)}>
              <option value="">{t("Tất cả")}</option>
              {people.map((p) => <option key={p.id} value={p.id}>{p.displayName || p.email || p.id.slice(0, 8)}</option>)}
            </select>
          </Field>
        )}
        <ExportPdf filter={filter} />
        {can("tasks.admin") && <Recompute month={to} />}
        {data && !data.allPeople && <span className="flex h-8 items-center"><InfoTip label={t("Hướng dẫn")} align="right">{t("Bạn chỉ xem được số liệu của chính mình.")}</InfoTip></span>}
      </div>
      <ErrorBox error={list.error ? errorMessage(list.error) : null} />
      {data?.truncated && <p className="text-xs text-warning">{t("Chỉ hiện các tháng mới nhất; chọn ít tháng hơn hoặc một người để xem phần còn lại.")}</p>}
      {list.isLoading ? <Skeleton rows={6} />
        : data && !data.allPeople && !data.ownPersonId ? <Empty>{t("Tài khoản của bạn chưa được nối với người nào trong Task. Quản trị viên nối ở trang người.")}</Empty>
        : rows.length === 0 ? <Empty>{t("Chưa có số liệu.")}</Empty>
        : <StatsTable rows={rows} name={name} />}
    </div>
  );
}

function StatsTable({ rows, name }: { rows: Row[]; name: (id: string) => string }) {
  return (
    <div className="overflow-x-auto rounded-lg border border-line">
      <table className="w-full text-sm">
        <thead className="bg-surface-2 text-xs text-fg-muted">
          <tr>
            <th className="px-3 py-2 text-left">{t("Người")}</th>
            <th className="px-3 py-2 text-left">{t("Tháng")}</th>
            {METRICS.map((m) => <th key={m} className="px-3 py-2 text-right">{metricLabel(m)}</th>)}
          </tr>
        </thead>
        <tbody>
          {rows.map((r) => (
            <tr key={`${r.personId}:${r.month}`} className="border-t border-line">
              <td className="px-3 py-1.5">{name(r.personId)}</td>
              <td className="px-3 py-1.5 mono">{r.month}</td>
              {METRICS.map((m) => {
                const v = r.values.get(m);
                return (
                  <td key={m} className="px-3 py-1.5 text-right mono">
                    {v ? <>{formatValue(m, v.value)} <span className="text-xs text-fg-subtle" title={t("Cỡ mẫu")}>n={v.sample}</span></> : <span className="text-fg-subtle">–</span>}
                  </td>
                );
              })}
            </tr>
          ))}
        </tbody>
      </table>
    </div>
  );
}

function ExportPdf({ filter }: { filter: { workspaceId: string; personId: string; fromMonth: string; toMonth: string } }) {
  const exportPdf = useMutation({ mutationFn: () => api.tasksQuality.exportTaskQualityPdf({ ...filter, labels: pdfLabels() }) });
  const result = exportPdf.data;
  return (
    <div className="flex items-center gap-2">
      <button className="btn-ghost" disabled={exportPdf.isPending} onClick={() => exportPdf.mutate()}><FileDown size={14} />{exportPdf.isPending ? t("Đang xuất…") : t("Xuất PDF")}</button>
      {result && <a className="btn-ghost" href={`/files/${result.fileId}`} target="_blank" rel="noopener noreferrer"><Download size={14} />{result.fileName}</a>}
      {exportPdf.error && <span className="text-xs text-danger">{errorMessage(exportPdf.error)}</span>}
    </div>
  );
}

function Recompute({ month }: { month: string }) {
  const ws = useWorkspaceId();
  const queries = useQueryClient();
  const compute = useMutation({
    mutationFn: () => api.tasksQuality.computeTaskQuality({ workspaceId: ws, month }),
    onSuccess: () => void queries.invalidateQueries({ queryKey: ["task-quality", ws] }),
  });
  return (
    <div className="flex items-center gap-2">
      <button className="btn-ghost" disabled={compute.isPending || !month} onClick={() => compute.mutate()} title={t("Tính lại tháng {m} cho mọi người", { m: month })}>
        <RefreshCw size={14} />{compute.isPending ? t("Đang tính…") : t("Tính lại")}
      </button>
      {compute.data && <span className="text-xs text-fg-muted">{t("{m}: {n} chỉ số, {p} người", { m: compute.data.month, n: compute.data.snapshots, p: compute.data.people })}</span>}
      {compute.error && <span className="text-xs text-danger">{errorMessage(compute.error)}</span>}
    </div>
  );
}
