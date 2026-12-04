import { useState } from "react";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { CalendarRange, FilePlus, FileUp, LayoutTemplate, Sparkles, Trash2 } from "lucide-react";
import { Link } from "@tanstack/react-router";
import { api, errorMessage, type ReportLayout } from "@copilot/client";
import { Badge, Card, ConfirmDialog, Empty, ErrorBox, PageHeader, RelTime, Sheet, Skeleton, t } from "@copilot/ui";
import { ImportLayoutDialog } from "./ImportLayoutDialog";
import { emptyBody, newLayoutId, writeDraft } from "./layoutTypes";
import { useReportScope } from "./useReportScope";

type Picker = "preset" | "template" | "import" | null;

export function ReportsHome({ projectId }: { projectId: string }) {
  const scope = useReportScope(projectId);
  const [picker, setPicker] = useState<Picker>(null);
  const [removing, setRemoving] = useState<ReportLayout | null>(null);
  const queries = useQueryClient();
  const layouts = useQuery({ queryKey: ["report-layouts", projectId], queryFn: () => api.tasksReports.listReportLayouts({ projectId, templatesOnly: false }) });
  const remove = useMutation({
    mutationFn: (key: string) => api.tasksReports.deleteReportLayout({ projectId, layoutKey: key }),
    onSuccess: () => { setRemoving(null); void queries.invalidateQueries({ queryKey: ["report-layouts", projectId] }); },
  });
  const start = (name: string, body: string, warnings: string[] = []) => {
    writeDraft({ name, body, warnings });
    setPicker(null);
    void scope.openLayout(newLayoutId);
  };
  const rows = layouts.data?.layouts ?? [];
  const actions = <>
    {projectId && <Link className="btn-ghost" to="/p/$projectId/sprint-report/$templateId" params={{ projectId, templateId: "sprint" }}><CalendarRange size={14} />{t("Báo cáo sprint")}</Link>}
    {scope.canWrite && <>
      <button className="btn-ghost" onClick={() => setPicker("preset")}><Sparkles size={14} />{t("Từ preset")}</button>
      <button className="btn-ghost" onClick={() => setPicker("template")}><LayoutTemplate size={14} />{t("Từ mẫu")}</button>
      <button className="btn-ghost" onClick={() => setPicker("import")}><FileUp size={14} />{t("Nhập từ file")}</button>
      <button className="btn-primary" onClick={() => start(t("Layout mới"), JSON.stringify(emptyBody()))}><FilePlus size={14} />{t("Trống")}</button>
    </>}
  </>;
  return (
    <div className="page">
      <div className="page-body">
        <PageHeader title={t(projectId ? "Layout báo cáo" : "Báo cáo hợp nhất")} actions={actions} />
        <ErrorBox error={layouts.error ? errorMessage(layouts.error) : null} />
        {layouts.isLoading ? <Skeleton rows={3} /> : rows.length === 0 ? <Empty>{t("Chưa có layout báo cáo.")}</Empty> : (
          <div className="grid grid-cols-[repeat(auto-fill,minmax(16rem,1fr))] gap-3">
            {rows.map((l) => (
              <div key={l.layoutKey} className="flex h-full flex-col gap-1 rounded-xl border border-line bg-surface p-4 hover:bg-surface-2">
                <div className="flex items-center gap-2">
                  <button className="min-w-0 flex-1 truncate text-left font-medium hover:underline" onClick={() => void scope.openLayout(l.layoutKey)}>{l.name}</button>
                  {l.isTemplate && <Badge tone="violet">{t("Mẫu")}</Badge>}
                  {scope.canWrite && <button className="btn-ghost px-1.5" aria-label={t("Xoá")} title={t("Xoá")} onClick={() => setRemoving(l)}><Trash2 size={14} /></button>}
                </div>
                <div className="mt-auto flex items-center justify-between gap-2 pt-1 text-xs text-fg-subtle">
                  <span>{t("Phiên bản {n}", { n: l.version })}</span><RelTime at={l.createdAt} />
                </div>
              </div>
            ))}
          </div>
        )}
        <Snapshots projectId={projectId} canWrite={scope.canWrite} />
      </div>
      {picker === "preset" && <PresetPicker onClose={() => setPicker(null)} onPick={start} />}
      {picker === "template" && <TemplatePicker onClose={() => setPicker(null)} onPick={start} />}
      {picker === "import" && <ImportLayoutDialog projectId={projectId} workspaceId={scope.workspaceId} onClose={() => setPicker(null)} onImported={start} />}
      {removing && (
        <ConfirmDialog title={t("Xoá layout")} action={t("Xoá")} busy={remove.isPending} onClose={() => setRemoving(null)} onConfirm={() => remove.mutate(removing.layoutKey)}>
          {t("Xoá mọi phiên bản của {name}?", { name: removing.name })}
          <ErrorBox error={remove.error ? errorMessage(remove.error) : null} />
        </ConfirmDialog>
      )}
    </div>
  );
}

function PresetPicker({ onClose, onPick }: { onClose: () => void; onPick: (name: string, body: string) => void }) {
  const presets = useQuery({ queryKey: ["report-layout-presets"], queryFn: () => api.tasksReports.listReportLayoutPresets({}) });
  return (
    <Sheet title={t("Từ preset")} onClose={onClose}>
      <ErrorBox error={presets.error ? errorMessage(presets.error) : null} />
      {presets.isLoading ? <Skeleton rows={3} /> : (
        <div className="flex flex-col gap-2">
          {(presets.data?.presets ?? []).map((p) => (
            <button key={p.key} className="rounded-md border border-line px-3 py-2 text-left text-sm hover:bg-surface-2" onClick={() => onPick(p.name, p.bodyJson)}>{p.name}</button>
          ))}
        </div>
      )}
    </Sheet>
  );
}

function TemplatePicker({ onClose, onPick }: { onClose: () => void; onPick: (name: string, body: string) => void }) {
  const templates = useQuery({ queryKey: ["report-layout-templates"], queryFn: () => api.tasksReports.listReportLayouts({ projectId: "", templatesOnly: true }) });
  const rows = templates.data?.layouts ?? [];
  return (
    <Sheet title={t("Từ mẫu")} onClose={onClose}>
      <ErrorBox error={templates.error ? errorMessage(templates.error) : null} />
      {templates.isLoading ? <Skeleton rows={3} /> : rows.length === 0 ? <Empty>{t("Chưa có mẫu layout.")}</Empty> : (
        <div className="flex flex-col gap-2">
          {rows.map((l) => (
            <button key={l.layoutKey} className="rounded-md border border-line px-3 py-2 text-left text-sm hover:bg-surface-2" onClick={() => onPick(l.name, l.bodyJson)}>{l.name}</button>
          ))}
        </div>
      )}
    </Sheet>
  );
}

function Snapshots({ projectId, canWrite }: { projectId: string; canWrite: boolean }) {
  const queries = useQueryClient();
  const snapshots = useQuery({ queryKey: ["report-snapshots", projectId], queryFn: () => api.tasksReports.listReportSnapshots({ projectId }) });
  const publish = useMutation({
    mutationFn: (v: { id: string; published: boolean }) => api.tasksReports.setReportSnapshotPublished({ snapshotId: v.id, published: v.published }),
    onSuccess: () => void queries.invalidateQueries({ queryKey: ["report-snapshots", projectId] }),
  });
  const rows = snapshots.data?.snapshots ?? [];
  return (
    <Card title={t("Snapshot")}>
      <ErrorBox error={snapshots.error ? errorMessage(snapshots.error) : publish.error ? errorMessage(publish.error) : null} />
      {snapshots.isLoading ? <Skeleton rows={2} /> : rows.length === 0 ? <Empty>{t("Chưa có snapshot.")}</Empty> : (
        <table className="w-full text-sm">
          <thead><tr className="text-left text-xs text-fg-subtle"><th className="py-1">{t("Kỳ")}</th><th>{t("Layout")}</th><th>{t("Tạo lúc")}</th><th>{t("Công khai")}</th></tr></thead>
          <tbody>
            {rows.map((s) => (
              <tr key={s.id} className="border-t border-line">
                <td className="py-1.5 mono">{s.periodStart} – {s.periodEnd}</td>
                <td className="mono text-xs text-fg-muted">{s.layoutKey.slice(0, 8)}</td>
                <td><RelTime at={s.createdAt} /></td>
                <td>
                  <label className="inline-flex items-center gap-2">
                    <input type="checkbox" checked={s.published} disabled={!canWrite || !projectId || publish.isPending}
                      onChange={(e) => publish.mutate({ id: s.id, published: e.target.checked })} />
                    {s.published ? t("Công khai") : t("Riêng tư")}
                  </label>
                </td>
              </tr>
            ))}
          </tbody>
        </table>
      )}
    </Card>
  );
}
