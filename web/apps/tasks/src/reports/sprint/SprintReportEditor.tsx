import { useRef, useState, type RefObject } from "react";
import { useNavigate } from "@tanstack/react-router";
import { ArrowLeft, Camera, Copy, Download, FileText, Printer, Save } from "lucide-react";
import { errorMessage } from "@copilot/client";
import { Badge, ErrorBox, languages, Skeleton, t, type Lang } from "@copilot/ui";
import { useReportScope } from "../useReportScope";
import { SprintOptions } from "./SprintOptions";
import { SprintReportView } from "./SprintReportView";
import { download, printHtml, toCsv, toMarkdown } from "./sprintExport";
import { knownValues } from "./sprintModel";
import type { ReportConfig, SprintData, SprintItem } from "./sprintTypes";
import { useLoadedTemplate, useSaveTemplate, type LoadedTemplate } from "./useReportTemplate";
import { useSprintData } from "./useSprintData";

export function SprintReportEditor({ projectId, templateRef }: { projectId: string; templateRef: string }) {
  const { template, loading, error } = useLoadedTemplate(templateRef);
  if (loading) return <div className="page"><Skeleton rows={6} /></div>;
  if (!template) return <div className="page"><ErrorBox error={error ? errorMessage(error) : t("Không tìm thấy mẫu báo cáo.")} /></div>;
  return <Editor key={template.id} projectId={projectId} template={template} />;
}

function Editor({ projectId, template }: { projectId: string; template: LoadedTemplate }) {
  const scope = useReportScope(projectId);
  const navigate = useNavigate();
  const [config, setConfig] = useState<ReportConfig>(template.config);
  const [name, setName] = useState(template.name);
  const [sprintId, setSprintId] = useState("");
  const [sample, setSample] = useState(!projectId);
  const sprint = useSprintData(projectId, sprintId, sample);
  const save = useSaveTemplate();
  const preview = useRef<HTMLDivElement>(null);
  const openTemplate = (id: string) => projectId
    ? navigate({ to: "/p/$projectId/sprint-report/$templateId", params: { projectId, templateId: id } })
    : navigate({ to: "/overview/report-templates/$templateId", params: { templateId: id } });
  const saveAs = (copy: boolean) => save.mutate(
    { id: copy || template.builtin ? "" : template.id, kind: template.kind, name: copy ? t("{name} (bản sao)", { name }) : name, config },
    { onSuccess: (r) => { if (r.template && (copy || template.builtin)) void openTemplate(r.template.id); } },
  );
  const back = () => void (projectId ? scope.openHome() : navigate({ to: "/overview/$section", params: { section: "templates" } }));
  const data = sprint.data;
  const editable = !!projectId && !sprint.isSample && scope.canWrite;
  const error = save.error ?? sprint.live.error ?? sprint.note.error ?? sprint.goal.error ?? sprint.snapshot.error;
  const edits = editable ? { onNote: (item: SprintItem, note: string) => sprint.note.mutate({ item, note }), onGoal: (g: string) => sprint.goal.mutate(g) } : {};
  return (
    <div className="page">
      <div className="page-body">
        <TitleBar name={name} setName={setName} builtin={template.builtin} busy={save.isPending} onBack={back} onSave={saveAs} />
        <DataBar projectId={projectId} data={data} config={config} setConfig={setConfig} name={name} sprintId={sprintId} setSprintId={setSprintId} sprint={sprint}
          setSample={setSample} editable={editable} preview={preview} />
        <ErrorBox error={error ? errorMessage(error) : null} />
        <div className="grid gap-4 lg:grid-cols-[minmax(0,2fr)_minmax(0,3fr)]">
          <SprintOptions config={config} onChange={setConfig} known={knownValues(data?.items ?? [])} />
          <div ref={preview} className="min-w-0">
            {!data ? <Skeleton rows={8} /> : <SprintReportView key={`${data.sprint?.id}-${sprint.isSample}`} data={data} config={config} edits={edits} />}
          </div>
        </div>
      </div>
    </div>
  );
}

function TitleBar({ name, setName, builtin, busy, onBack, onSave }: {
  name: string; setName: (v: string) => void; builtin: boolean; busy: boolean; onBack: () => void; onSave: (copy: boolean) => void;
}) {
  return (
    <div className="flex min-h-9 flex-wrap items-center gap-2">
      <button className="btn-ghost px-2" aria-label={t("Quay lại")} title={t("Quay lại")} onClick={onBack}><ArrowLeft size={16} /></button>
      <input className="input min-w-0 flex-1 font-semibold" value={name} onChange={(e) => setName(e.target.value)} aria-label={t("Tên mẫu")} />
      {builtin && <Badge tone="violet">{t("Mẫu có sẵn")}</Badge>}
      <button className="btn-primary" disabled={busy} onClick={() => onSave(false)}><Save size={14} />{builtin ? t("Tạo từ mẫu") : t("Lưu mẫu")}</button>
      {!builtin && <button className="btn-ghost" disabled={busy} onClick={() => onSave(true)}><Copy size={14} />{t("Nhân bản")}</button>}
    </div>
  );
}

function DataBar({ projectId, data, config, setConfig, name, sprintId, setSprintId, sprint, setSample, editable, preview }: {
  projectId: string; data: SprintData | undefined; config: ReportConfig; setConfig: (c: ReportConfig) => void; name: string; sprintId: string; setSprintId: (v: string) => void;
  sprint: ReturnType<typeof useSprintData>; setSample: (v: boolean) => void; editable: boolean; preview: RefObject<HTMLDivElement | null>;
}) {
  const fileName = (data?.sprint?.name ?? "report").replace(/[^\w.-]+/g, "-");
  return (
    <div className="flex flex-wrap items-center gap-2">
      {projectId && (data?.sprints.length ?? 0) > 0 && (
        <select className="input w-auto" value={sprintId || data?.sprint?.id || ""} aria-label={t("Sprint")} onChange={(e) => setSprintId(e.target.value)}>
          {data?.sprints.map((s) => <option key={s.id} value={s.id}>{s.name} · {s.startsOn}</option>)}
        </select>
      )}
      <label className="flex items-center gap-1.5 text-sm">
        <input type="checkbox" checked={sprint.isSample} disabled={!projectId || sprint.forcedSample} onChange={(e) => setSample(e.target.checked)} />{t("Dữ liệu mẫu")}
      </label>
      {sprint.forcedSample && <Badge tone="amber">{t("Project chưa có dữ liệu sprint, đang xem dữ liệu mẫu")}</Badge>}
      <span className="flex-1" />
      <select className="input w-auto" value={config.language} aria-label={t("Ngôn ngữ báo cáo")} title={t("Ngôn ngữ báo cáo")}
        onChange={(e) => setConfig({ ...config, language: e.target.value as Lang })}>
        {languages.map((l) => <option key={l.code} value={l.code}>{l.label}</option>)}
      </select>
      {data && <>
        <button className="btn-ghost" onClick={() => download(`${fileName}.md`, toMarkdown(data, config), "text/markdown")}><FileText size={14} />{t("Markdown")}</button>
        <button className="btn-ghost" onClick={() => download(`${fileName}.csv`, toCsv(data, config), "text/csv")}><Download size={14} />{t("Excel (CSV)")}</button>
        <button className="btn-ghost" onClick={() => printHtml(name, preview.current?.innerHTML ?? "")}><Printer size={14} />{t("PDF")}</button>
      </>}
      {editable && <button className="btn-ghost" disabled={sprint.snapshot.isPending} onClick={() => sprint.snapshot.mutate()}>
        <Camera size={14} />{sprint.snapshot.isSuccess ? t("Đã ghi snapshot") : t("Ghi snapshot")}</button>}
    </div>
  );
}
