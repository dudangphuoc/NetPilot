import { useState } from "react";
import { useMutation, useQuery } from "@tanstack/react-query";
import { Download, FileDown } from "lucide-react";
import { api, errorMessage } from "@copilot/client";
import { ErrorBox, Field, Sheet, t, useWorkspaceId } from "@copilot/ui";
import { useProject } from "./ProjectScope";

const kinds = [
  { key: "sprint", label: "Báo cáo sprint (iteration)" },
  { key: "roadmap", label: "Roadmap" },
  { key: "insights", label: "Insights" },
];

export function ReportExportDialog({ onClose }: { onClose: () => void }) {
  const project = useProject();
  const ws = useWorkspaceId();
  const [kind, setKind] = useState("sprint");
  const [templateId, setTemplateId] = useState("");
  const [iterationId, setIterationId] = useState("");
  const [viewId, setViewId] = useState("");
  const [labels, setLabels] = useState("");
  const templates = useQuery({ queryKey: ["task-templates", ws], queryFn: () => api.tasksReports.listTaskTemplates({ workspaceId: ws }), enabled: !!ws });
  const sprints = useQuery({ queryKey: ["task-sprints", ws, project.id], queryFn: () => api.tasks.listTaskSprints({ workspaceId: ws, projectId: project.id, includeClosed: true }), enabled: !!ws });
  const views = useQuery({ queryKey: ["project-views", project.id], queryFn: () => api.tasks.listProjectViews({ projectId: project.id }) });
  const iterations = (sprints.data?.sprints ?? []).filter((s) => s.fieldId);
  const exportPdf = useMutation({
    mutationFn: () => api.tasksReports.exportTaskProjectReport({
      projectId: project.id, kind, templateId, iterationId: kind === "sprint" ? iterationId : "", viewId: kind === "roadmap" ? viewId : "",
      labels: labels.split(",").map((l) => l.trim()).filter(Boolean),
    }),
  });
  const result = exportPdf.data;
  const footer = <>
    {result && <a className="btn-ghost" href={`/files/${result.fileId}`} target="_blank" rel="noopener noreferrer"><Download size={14} />{result.fileName}</a>}
    <button className="btn-primary" disabled={!templateId || exportPdf.isPending} onClick={() => exportPdf.mutate()}><FileDown size={14} />{exportPdf.isPending ? t("Đang xuất…") : t("Xuất PDF")}</button>
  </>;
  return (
    <Sheet title={t("Xuất báo cáo PDF")} subtitle={project.name} onClose={onClose} footer={footer}>
      <div className="space-y-3">
        <ErrorBox error={exportPdf.error ? errorMessage(exportPdf.error) : templates.error ? errorMessage(templates.error) : null} />
        <Field label={t("Loại báo cáo")}>
          <select className="input" value={kind} onChange={(e) => setKind(e.target.value)}>
            {kinds.map((k) => <option key={k.key} value={k.key}>{t(k.label)}</option>)}
          </select>
        </Field>
        <Field label={t("Template")}>
          <select className="input" value={templateId} onChange={(e) => setTemplateId(e.target.value)}>
            <option value="">{t("Chọn template…")}</option>
            {(templates.data?.templates ?? []).map((tp) => <option key={tp.id} value={tp.id}>{tp.name}</option>)}
          </select>
        </Field>
        {templates.data && templates.data.templates.length === 0 && <div className="text-xs text-fg-muted">{t("Project chưa có template DOCX; tải lên ở mục Template.")}</div>}
        {kind === "sprint" && (
          <Field label={t("Iteration")}>
            <select className="input" value={iterationId} onChange={(e) => setIterationId(e.target.value)}>
              <option value="">{t("Iteration hiện tại")}</option>
              {iterations.map((s) => <option key={s.id} value={s.id}>{s.name} · {s.startsOn} → {s.endsOn}</option>)}
            </select>
          </Field>
        )}
        {kind === "roadmap" && (
          <Field label={t("View")}>
            <select className="input" value={viewId} onChange={(e) => setViewId(e.target.value)}>
              <option value="">{t("View đầu tiên")}</option>
              {(views.data?.views ?? []).map((v) => <option key={v.id} value={v.id}>{v.name}</option>)}
            </select>
          </Field>
        )}
        <Field label={t("Chỉ item có nhãn (phân cách bằng dấu phẩy, trống: mọi item)")}>
          <input className="input" value={labels} onChange={(e) => setLabels(e.target.value)} />
        </Field>
      </div>
    </Sheet>
  );
}
