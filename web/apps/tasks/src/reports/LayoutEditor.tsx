import { useCallback, useState } from "react";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { ArrowLeft, Download, GripVertical, Plus, Save, Trash2 } from "lucide-react";
import { api, errorMessage } from "@copilot/client";
import { Badge, Card, cx, Empty, ErrorBox, Skeleton, t } from "@copilot/ui";
import { LayoutBlockForm } from "./LayoutBlockForm";
import { LayoutPreview } from "./LayoutPreview";
import { ReportFieldsButton } from "./ReportFieldsButton";
import { blockLabels, blockTypes, latestSunday, newBlock, newLayoutId, parseBody, readDraft, reportLangs, type Block, type BlockType, type LayoutBody, type ReportLang } from "./layoutTypes";
import { useReportScope } from "./useReportScope";

export function LayoutEditor({ projectId, layoutId }: { projectId: string; layoutId: string }) {
  const isNew = layoutId === newLayoutId;
  const layout = useQuery({
    queryKey: ["report-layout", projectId, layoutId],
    queryFn: () => api.tasksReports.getReportLayout({ projectId, layoutKey: layoutId }),
    enabled: !isNew,
  });
  if (isNew) {
    const draft = readDraft();
    return <Editor projectId={projectId} layoutKey="" initialName={draft.name || t("Layout mới")} initialBody={draft.body} initialWarnings={draft.warnings} />;
  }
  if (layout.isLoading) return <div className="page"><Skeleton rows={6} /></div>;
  const l = layout.data?.layout;
  if (layout.error || !l) return <div className="page"><ErrorBox error={layout.error ? errorMessage(layout.error) : t("Không tìm thấy layout.")} /></div>;
  return <Editor key={l.id} projectId={projectId} layoutKey={l.layoutKey} initialName={l.name} initialBody={l.bodyJson} initialWarnings={[]} />;
}

function Editor({ projectId, layoutKey, initialName, initialBody, initialWarnings }: {
  projectId: string; layoutKey: string; initialName: string; initialBody: string; initialWarnings: string[];
}) {
  const scope = useReportScope(projectId);
  const queries = useQueryClient();
  const [name, setName] = useState(initialName);
  const [body, setBody] = useState<LayoutBody>(() => parseBody(initialBody));
  const [selected, setSelected] = useState(body.blocks[0]?.id ?? "");
  const [periodEnd, setPeriodEnd] = useState(latestSunday());
  const [periodDays, setPeriodDays] = useState(7);
  const [language, setLanguage] = useState<ReportLang>(body.language ?? "en");
  const [snapshot, setSnapshot] = useState(false);
  const [adding, setAdding] = useState<BlockType>("paragraph");
  const [dragging, setDragging] = useState(-1);
  const [fieldError, setFieldError] = useState<string | null>(null);
  const [exported, setExported] = useState<{ fileId: string; fileName: string } | null>(null);
  const [warnings, setWarnings] = useState(initialWarnings);
  const json = JSON.stringify(body);
  const setBlocks = (blocks: Block[]) => setBody({ ...body, blocks });
  const select = useCallback((id: string) => setSelected(id), []);
  const refresh = () => void queries.invalidateQueries({ queryKey: ["report-layouts", projectId] });

  const saveAs = (isTemplate: boolean, key: string) => api.tasksReports.saveReportLayout({ projectId, layoutKey: key, name: name.trim() || t("Layout mới"), bodyJson: json, isTemplate });
  const save = useMutation({
    mutationFn: () => saveAs(false, layoutKey),
    onSuccess: (r) => {
      refresh();
      void queries.invalidateQueries({ queryKey: ["report-layout", projectId] });
      if (!layoutKey && r.layout) void scope.openLayout(r.layout.layoutKey);
    },
  });
  const template = useMutation({ mutationFn: () => saveAs(true, ""), onSuccess: refresh });
  const exportPdf = useMutation({
    mutationFn: async () => {
      const saved = await saveAs(false, layoutKey);
      const key = saved.layout?.layoutKey ?? layoutKey;
      return { key, file: await api.tasksReports.exportReportLayoutPdf({ projectId, layoutKey: key, periodEnd, periodDays, snapshot, language }) };
    },
    onSuccess: ({ key, file }) => {
      setExported({ fileId: file.fileId, fileName: file.fileName });
      setWarnings(file.warnings);
      refresh();
      void queries.invalidateQueries({ queryKey: ["report-snapshots", projectId] });
      if (!layoutKey) void scope.openLayout(key);
    },
  });

  const move = (from: number, to: number) => {
    if (from < 0 || from === to) return;
    const next = [...body.blocks];
    const [b] = next.splice(from, 1);
    next.splice(to, 0, b);
    setBlocks(next);
  };
  const add = () => {
    const b = newBlock(adding);
    setBlocks([...body.blocks, b]);
    setSelected(b.id);
  };
  const current = body.blocks.find((b) => b.id === selected);
  const error = save.error ?? template.error ?? exportPdf.error;

  return (
    <div className="page">
      <div className="page-body">
        <div className="flex min-h-9 flex-wrap items-center gap-2">
          <button className="btn-ghost px-2" aria-label={t("Quay lại")} title={t("Quay lại")} onClick={() => void scope.openHome()}><ArrowLeft size={16} /></button>
          <input className="input min-w-0 flex-1 font-semibold" value={name} onChange={(e) => setName(e.target.value)} aria-label={t("Tên")} disabled={!scope.canWrite} />
          <input className="input w-auto" type="date" value={periodEnd} onChange={(e) => setPeriodEnd(e.target.value)} aria-label={t("Kết thúc kỳ")} title={t("Kết thúc kỳ")} />
          <select className="input w-auto" value={periodDays} onChange={(e) => setPeriodDays(Number(e.target.value))} aria-label={t("Độ dài kỳ")}>
            <option value={7}>{t("7 ngày")}</option>
            <option value={14}>{t("14 ngày")}</option>
          </select>
          <select className="input w-auto" value={language} onChange={(e) => setLanguage(e.target.value as ReportLang)} aria-label={t("Ngôn ngữ báo cáo")} title={t("Ngôn ngữ báo cáo")}>
            {reportLangs.map((l) => <option key={l} value={l}>{l === "vi" ? t("Tiếng Việt") : t("Tiếng Anh")}</option>)}
          </select>
          {scope.canWrite && language !== (body.language ?? "en") && (
            <button className="btn-ghost" onClick={() => setBody({ ...body, language })}>{t("Đặt làm ngôn ngữ mặc định")}</button>
          )}
          {scope.canWrite && <>
            <button className="btn-primary" disabled={save.isPending} onClick={() => save.mutate()}><Save size={14} />{t("Lưu")}</button>
            <button className="btn-ghost" disabled={exportPdf.isPending} onClick={() => exportPdf.mutate()}><Download size={14} />{exportPdf.isPending ? t("Đang xuất…") : t("Xuất PDF")}</button>
            <label className="flex items-center gap-1.5 text-sm"><input type="checkbox" checked={snapshot} onChange={(e) => setSnapshot(e.target.checked)} />{t("Ghi snapshot")}</label>
            <button className="btn-ghost" disabled={template.isPending} onClick={() => template.mutate()}>{template.isSuccess ? t("Đã lưu mẫu") : t("Lưu thành mẫu")}</button>
            {projectId && scope.canAdmin && <ReportFieldsButton projectId={projectId} onError={setFieldError} />}
          </>}
        </div>
        <ErrorBox error={error ? errorMessage(error) : fieldError} />
        {(warnings.length > 0 || exported) && (
          <div className="flex flex-wrap items-center gap-2">
            {warnings.map((w) => <Badge key={w} tone="amber">{w}</Badge>)}
            {exported && <a className="btn-ghost" href={`/files/${exported.fileId}`} target="_blank" rel="noopener noreferrer"><Download size={14} />{exported.fileName}</a>}
          </div>
        )}
        <div className="grid gap-4 lg:grid-cols-[minmax(0,1fr)_minmax(0,1fr)]">
          <div className="flex min-w-0 flex-col gap-4">
            <Card title={t("Block")} actions={scope.canWrite && (
              <div className="flex items-center gap-2">
                <select className="input w-auto" value={adding} onChange={(e) => setAdding(e.target.value as BlockType)} aria-label={t("Loại")}>
                  {blockTypes.map((k) => <option key={k} value={k}>{t(blockLabels[k])}</option>)}
                </select>
                <button className="btn-ghost" onClick={add}><Plus size={14} />{t("Thêm")}</button>
              </div>
            )}>
              {body.blocks.length === 0 ? <Empty>{t("Chưa có block.")}</Empty> : (
                <ol className="flex flex-col gap-1">
                  {body.blocks.map((b, i) => (
                    <li key={b.id} draggable={scope.canWrite}
                      onDragStart={() => setDragging(i)} onDragEnd={() => setDragging(-1)}
                      onDragOver={(e) => e.preventDefault()} onDrop={() => { move(dragging, i); setDragging(-1); }}
                      className={cx("flex items-center gap-2 rounded-md border border-line px-2 py-1.5 text-sm", b.id === selected ? "bg-surface-2" : "hover:bg-surface-2", dragging === i && "opacity-50")}>
                      {scope.canWrite && <GripVertical size={14} className="shrink-0 cursor-grab text-fg-subtle" />}
                      <button className="min-w-0 flex-1 truncate text-left" onClick={() => setSelected(b.id)}>
                        <span className="text-fg-muted">{t(blockLabels[b.type] ?? b.type)}</span>
                        {b.text && <span className="ml-2">{b.text}</span>}
                        {b.binding && <span className="mono ml-2 text-xs text-fg-subtle">{b.binding.source}</span>}
                      </button>
                      {scope.canWrite && (
                        <button className="btn-ghost px-1.5" aria-label={t("Xoá")} title={t("Xoá")} onClick={() => setBlocks(body.blocks.filter((x) => x.id !== b.id))}><Trash2 size={14} /></button>
                      )}
                    </li>
                  ))}
                </ol>
              )}
            </Card>
            {current && scope.canWrite && (
              <Card title={t(blockLabels[current.type] ?? current.type)}>
                <LayoutBlockForm key={current.id} projectId={projectId} block={current} onChange={(b) => setBlocks(body.blocks.map((x) => (x.id === b.id ? b : x)))} />
              </Card>
            )}
          </div>
          <LayoutPreview projectId={projectId} body={json} periodEnd={periodEnd} periodDays={periodDays} language={language} onSelect={select} />
        </div>
      </div>
    </div>
  );
}
