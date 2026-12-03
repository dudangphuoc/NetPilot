import { useState } from "react";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { Download, Upload } from "lucide-react";
import { api, errorMessage, errorReason, type ExportTaskPdfResponse, type TaskTemplateSection } from "@copilot/client";
import { Badge, Card, cx, Empty, ErrorBox, Field, PageHeader, RelTime, Skeleton, t, useWorkspaceId } from "@copilot/ui";
import { useProjects } from "./taskData";
import { useProjectCan } from "./projectCan";

const DOCX = "application/vnd.openxmlformats-officedocument.wordprocessingml.document";
const MAX_ITEMS = 100;

export function TemplatesPage() {
  const ws = useWorkspaceId();
  const [templateId, setTemplateId] = useState("");
  const [itemIds, setItemIds] = useState<string[]>([]);
  const templates = useQuery({ queryKey: ["task-templates", ws], queryFn: () => api.tasksReports.listTaskTemplates({ workspaceId: ws }), enabled: !!ws });
  const rows = templates.data?.templates ?? [];
  const chosen = templateId || rows[0]?.id || "";
  return (
    <div className="min-h-0 flex-1 overflow-y-auto p-4">
      <PageHeader title={t("Template")}>{t("Tải template DOCX lên, chỉnh từng section rồi xuất PDF cho các task đã chọn.")}</PageHeader>
      <div className="grid gap-4 lg:grid-cols-[16rem_1fr]">
        <div className="space-y-3">
          <UploadTemplate onUploaded={setTemplateId} />
          <ErrorBox error={templates.error ? errorMessage(templates.error) : null} />
          {templates.isLoading ? <Skeleton rows={3} /> : rows.length === 0 ? <Empty>{t("Chưa có template nào.")}</Empty> : (
            <div className="space-y-1">
              {rows.map((tpl) => (
                <button key={tpl.id} onClick={() => setTemplateId(tpl.id)}
                  className={cx("block w-full rounded-md px-2 py-1.5 text-left text-sm hover:bg-surface-2", tpl.id === chosen && "bg-surface-2")}>
                  <div className="truncate font-medium">{tpl.name}</div>
                  <div className="text-xs text-fg-subtle">{t("{n} section", { n: tpl.sectionCount })} · <RelTime at={tpl.updatedAt} /></div>
                </button>
              ))}
            </div>
          )}
        </div>
        <div className="min-w-0 space-y-4">
          {chosen && <Sections key={chosen} templateId={chosen} itemIds={itemIds} />}
          {chosen && <ExportPanel templateId={chosen} itemIds={itemIds} setItemIds={setItemIds} />}
        </div>
      </div>
    </div>
  );
}

function UploadTemplate({ onUploaded }: { onUploaded: (id: string) => void }) {
  const ws = useWorkspaceId();
  const can = useProjectCan();
  const queries = useQueryClient();
  const upload = useMutation({
    mutationFn: async (f: File) => {
      const file = await api.files.upload({ workspaceId: ws, name: f.name, mediaType: f.type || DOCX, content: new Uint8Array(await f.arrayBuffer()) });
      return api.tasksReports.uploadTaskTemplate({ workspaceId: ws, name: "", fileId: file.file?.id ?? "" });
    },
    onSuccess: (r) => { void queries.invalidateQueries({ queryKey: ["task-templates", ws] }); if (r.template) onUploaded(r.template.id); },
  });
  if (!can("tasks.write")) return null;
  return (
    <div className="space-y-2">
      <label className={cx("btn-primary w-full cursor-pointer", upload.isPending && "pointer-events-none opacity-50")}>
        <Upload size={14} />{upload.isPending ? t("Đang tách section…") : t("Tải DOCX lên")}
        <input type="file" accept=".docx" className="hidden" onChange={(e) => { const f = e.target.files?.[0]; e.target.value = ""; if (f) upload.mutate(f); }} />
      </label>
      <ErrorBox error={upload.error ? errorMessage(upload.error) : null} />
    </div>
  );
}

function Sections({ templateId, itemIds }: { templateId: string; itemIds: string[] }) {
  const ws = useWorkspaceId();
  const [key, setKey] = useState("");
  const sections = useQuery({
    queryKey: ["task-template-sections", ws, templateId],
    queryFn: () => api.tasksReports.listTaskTemplateSections({ workspaceId: ws, templateId }),
    enabled: !!ws,
  });
  const rows = sections.data?.sections ?? [];
  const current = rows.find((s) => s.key === key) ?? rows[0];
  return (
    <Card title={t("Section")}>
      <ErrorBox error={sections.error ? errorMessage(sections.error) : null} />
      {sections.isLoading ? <Skeleton rows={4} /> : rows.length === 0 ? <Empty>{t("Template chưa có section.")}</Empty> : (
        <div className="grid gap-3 md:grid-cols-[12rem_1fr]">
          <ol className="space-y-1">
            {rows.map((s) => (
              <li key={s.key}>
                <button onClick={() => setKey(s.key)} className={cx("w-full rounded-md px-2 py-1 text-left text-sm hover:bg-surface-2", s.key === current?.key && "bg-surface-2")}>
                  <div className="flex items-center gap-1"><span className="mono text-xs text-fg-muted">{s.key}</span><Badge>{s.kind}</Badge><span className="ml-auto text-xs text-fg-subtle">v{s.version}</span></div>
                  <div className="truncate">{s.title}</div>
                </button>
              </li>
            ))}
          </ol>
          {current && <SectionEditor key={`${current.key}:${current.version}`} section={current} itemIds={itemIds} />}
        </div>
      )}
    </Card>
  );
}

function SectionEditor({ section, itemIds }: { section: TaskTemplateSection; itemIds: string[] }) {
  const ws = useWorkspaceId();
  const can = useProjectCan();
  const queries = useQueryClient();
  const [title, setTitle] = useState(section.title);
  const [html, setHtml] = useState(section.html);
  const [preview, setPreview] = useState<{ whole: boolean } | null>(null);
  const dirty = title !== section.title || html !== section.html;
  const save = useMutation({
    mutationFn: () => api.tasksReports.updateTaskTemplateSection({ workspaceId: ws, templateId: section.templateId, key: section.key, title, html, expectedVersion: section.version }),
    onSuccess: () => {
      void queries.invalidateQueries({ queryKey: ["task-template-sections", ws, section.templateId] });
      void queries.invalidateQueries({ queryKey: ["task-templates", ws] });
    },
  });
  const conflict = save.error && errorReason(save.error) === "CONCURRENCY_CONFLICT";
  return (
    <div className="min-w-0 space-y-3">
      {conflict ? <ErrorBox error={t("Section vừa được sửa ở nơi khác. Tải lại để xem phiên bản mới rồi sửa lại.")} /> : <ErrorBox error={save.error ? errorMessage(save.error) : null} />}
      <fieldset disabled={!can("tasks.write") || save.isPending} className="space-y-3">
        <Field label={t("Tiêu đề")}><input className="input" value={title} onChange={(e) => setTitle(e.target.value)} /></Field>
        <Field label={t("HTML (biến {{…}}; CSS đặt trong thẻ <style>)")}>
          <textarea className="input mono min-h-72 text-xs" value={html} onChange={(e) => setHtml(e.target.value)} spellCheck={false} />
        </Field>
      </fieldset>
      <div className="flex flex-wrap items-center gap-2">
        <span className="text-xs text-fg-subtle">{t("Phiên bản {n}", { n: section.version })} · <RelTime at={section.createdAt} /></span>
        <span className="flex-1" />
        <button className="btn-ghost" onClick={() => setPreview({ whole: false })}>{t("Xem trước section")}</button>
        <button className="btn-ghost" onClick={() => setPreview({ whole: true })}>{t("Xem trước tài liệu")}</button>
        <button className="btn-ghost" disabled={!dirty || save.isPending} onClick={() => { setTitle(section.title); setHtml(section.html); save.reset(); }}>{t("Huỷ")}</button>
        {can("tasks.write") && <button className="btn-primary" disabled={!dirty || save.isPending} onClick={() => save.mutate()}>{t("Lưu thành phiên bản {n}", { n: section.version + 1 })}</button>}
      </div>
      {preview && <Preview templateId={section.templateId} sectionKey={preview.whole ? "" : section.key} version={section.version} itemIds={itemIds} stale={dirty} />}
    </div>
  );
}

function Preview({ templateId, sectionKey, version, itemIds, stale }: { templateId: string; sectionKey: string; version: number; itemIds: string[]; stale: boolean }) {
  const ws = useWorkspaceId();
  const preview = useQuery({
    queryKey: ["task-template-preview", ws, templateId, sectionKey, version, itemIds],
    queryFn: () => api.tasksReports.previewTaskTemplateSection({ workspaceId: ws, templateId, key: sectionKey, itemIds }),
    enabled: !!ws,
  });
  return (
    <div className="space-y-1">
      <div className="text-xs text-fg-subtle">
        {itemIds.length === 0 ? t("Xem trước với dữ liệu rỗng; chọn task ở dưới để có dữ liệu thật.") : t("Xem trước với {n} task đã chọn.", { n: itemIds.length })}
        {stale && ` ${t("Xem trước dùng bản đã lưu, chưa gồm thay đổi đang sửa.")}`}
      </div>
      <ErrorBox error={preview.error ? errorMessage(preview.error) : null} />
      {preview.isLoading ? <Skeleton rows={4} /> : (
        <iframe title={t("Xem trước")} sandbox="" srcDoc={preview.data?.html ?? ""} className="h-96 w-full rounded-md border border-line bg-white" />
      )}
    </div>
  );
}

function ExportPanel({ templateId, itemIds, setItemIds }: { templateId: string; itemIds: string[]; setItemIds: (ids: string[]) => void }) {
  const ws = useWorkspaceId();
  const can = useProjectCan();
  const projects = useProjects();
  const [projectId, setProjectId] = useState("");
  const [result, setResult] = useState<ExportTaskPdfResponse | null>(null);
  const items = useQuery({
    queryKey: ["task-options", ws, projectId],
    queryFn: () => api.tasks.listTaskItems({ workspaceId: ws, projectId, limit: 200 }),
    enabled: !!ws,
  });
  const exportPdf = useMutation({
    mutationFn: () => api.tasksReports.exportTaskPdf({ workspaceId: ws, templateId, itemIds }),
    onSuccess: setResult,
  });
  const rows = items.data?.items ?? [];
  const toggle = (id: string) => { setResult(null); setItemIds(itemIds.includes(id) ? itemIds.filter((x) => x !== id) : [...itemIds, id].slice(0, MAX_ITEMS)); };
  return (
    <Card title={t("Xuất PDF")} actions={<span className="text-xs text-fg-muted">{t("Đã chọn {n}/{max}", { n: itemIds.length, max: MAX_ITEMS })}</span>}>
      <ErrorBox error={items.error ? errorMessage(items.error) : exportPdf.error ? errorMessage(exportPdf.error) : null} />
      <div className="mb-2 flex flex-wrap gap-2">
        <select className="input w-auto" value={projectId} onChange={(e) => setProjectId(e.target.value)} aria-label={t("Dự án")}>
          <option value="">{t("Mọi dự án")}</option>
          {projects.map((p) => <option key={p.id} value={p.id}>{p.key} · {p.name}</option>)}
        </select>
        <button className="btn-ghost" disabled={itemIds.length === 0} onClick={() => { setResult(null); setItemIds([]); }}>{t("Bỏ chọn")}</button>
        <span className="flex-1" />
        {result && <a className="btn-ghost" href={`/files/${result.fileId}`} target="_blank" rel="noopener noreferrer"><Download size={14} />{result.fileName}</a>}
        {can("tasks.write") && <button className="btn-primary" disabled={itemIds.length === 0 || exportPdf.isPending} onClick={() => exportPdf.mutate()}>
          {exportPdf.isPending ? t("Đang xuất…") : t("Xuất PDF")}
        </button>}
      </div>
      {items.isLoading ? <Skeleton rows={4} /> : rows.length === 0 ? <Empty>{t("Chưa có task nào.")}</Empty> : (
        <ul className="max-h-72 space-y-0.5 overflow-y-auto text-sm">
          {rows.map((i) => (
            <li key={i.id}>
              <label className="flex cursor-pointer items-center gap-2 rounded px-1 py-0.5 hover:bg-surface-2">
                <input type="checkbox" checked={itemIds.includes(i.id)} onChange={() => toggle(i.id)} />
                <span className="mono shrink-0 text-xs text-fg-muted">{i.key}</span>
                <span className="min-w-0 flex-1 truncate">{i.title}</span>
                <span className="shrink-0 text-xs text-fg-subtle">{i.status}</span>
              </label>
            </li>
          ))}
        </ul>
      )}
    </Card>
  );
}
