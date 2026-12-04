import { useState } from "react";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { Trash2 } from "lucide-react";
import { Link } from "@tanstack/react-router";
import { api, errorMessage, type ReportLayout, type TaskProjectTemplate } from "@copilot/client";
import { ReportTemplatesCard } from "../reports/sprint/ReportTemplatesCard";
import { Badge, Card, ConfirmDialog, Empty, ErrorBox, PageHeader, RelTime, Skeleton, t } from "@copilot/ui";

const grid = "grid grid-cols-[repeat(auto-fill,minmax(16rem,1fr))] gap-3";
const card = "flex h-full flex-col gap-1 rounded-xl border border-line bg-surface p-4";

export function TemplatesPage() {
  const projects = useQuery({ queryKey: ["task-project-templates"], queryFn: () => api.tasks.listTaskProjectTemplates({}) });
  const layouts = useQuery({ queryKey: ["report-layout-templates"], queryFn: () => api.tasksReports.listReportLayouts({ projectId: "", templatesOnly: true }) });
  const all = (projects.data?.templates ?? []).filter((x) => x.id !== "none");
  const mine = all.filter((x) => x.kind === "user");
  const builtin = all.filter((x) => x.kind !== "user");
  const [deleting, setDeleting] = useState<TaskProjectTemplate | null>(null);
  const remove = useDeleteTemplate();
  const error = projects.error ?? layouts.error ?? remove.error;
  return (
    <div className="page">
      <div className="page-body">
        <PageHeader title={t("Mẫu")}>{t("Mẫu project dùng khi Tạo project; mẫu layout dùng khi tạo layout báo cáo Từ mẫu.")}</PageHeader>
        <ErrorBox error={error ? errorMessage(error) : null} />
        <Card title={t("Mẫu của bạn")}>
          {projects.isLoading ? <Skeleton rows={2} /> : mine.length === 0 ? <Empty>{t("Chưa có mẫu. Dùng Lưu thành mẫu ở danh sách project.")}</Empty> : (
            <div className={grid}>{mine.map((x) => <ProjectTemplateCard key={x.id} template={x} onDelete={() => setDeleting(x)} />)}</div>
          )}
        </Card>
        <Card title={t("Mẫu có sẵn")}>
          {projects.isLoading ? <Skeleton rows={2} /> : <div className={grid}>{builtin.map((x) => <ProjectTemplateCard key={x.id} template={x} />)}</div>}
        </Card>
        <ReportTemplatesCard />
        <Card title={t("Mẫu layout báo cáo")}>
          {layouts.isLoading ? <Skeleton rows={2} /> : (layouts.data?.layouts ?? []).length === 0 ? <Empty>{t("Chưa có layout báo cáo.")}</Empty> : (
            <div className={grid}>{(layouts.data?.layouts ?? []).map((l) => <LayoutCard key={l.id} layout={l} />)}</div>
          )}
        </Card>
        {deleting && (
          <ConfirmDialog title={t("Xoá mẫu {name}?", { name: deleting.name })} action={t("Xoá")} busy={remove.isPending}
            onConfirm={() => { remove.mutate(deleting.id); setDeleting(null); }} onClose={() => setDeleting(null)}>
            {t("Chỉ xoá mẫu; project gốc và các project đã tạo từ mẫu giữ nguyên.")}
          </ConfirmDialog>
        )}
      </div>
    </div>
  );
}

function useDeleteTemplate() {
  const qc = useQueryClient();
  return useMutation({
    mutationFn: (templateId: string) => api.tasks.deleteProjectTemplate({ templateId }),
    onSuccess: () => qc.invalidateQueries({ queryKey: ["task-project-templates"] }),
  });
}

function ProjectTemplateCard({ template: x, onDelete }: { template: TaskProjectTemplate; onDelete?: () => void }) {
  return (
    <div className={card}>
      <div className="flex items-center gap-2">
        <span className="min-w-0 flex-1 truncate font-medium">{x.name}</span>
        {onDelete && <button type="button" className="btn-ghost h-6 px-1.5 text-fg-muted" aria-label={t("Xoá mẫu")} onClick={onDelete}><Trash2 size={13} /></button>}
      </div>
      {x.description && <div className="line-clamp-2 text-xs text-fg-muted">{x.description}</div>}
      <div className="mt-auto pt-1 text-xs text-fg-subtle">{t("{n} trường · {v} view · {w} workflow", { n: x.fields.length, v: x.views.length, w: x.workflowCount })}</div>
    </div>
  );
}

function LayoutCard({ layout: l }: { layout: ReportLayout }) {
  const link = l.projectId
    ? <Link to="/p/$projectId/reports/$layoutId" params={{ projectId: l.projectId, layoutId: l.layoutKey }} className="min-w-0 flex-1 truncate font-medium hover:underline">{l.name}</Link>
    : <Link to="/overview/reports/$layoutId" params={{ layoutId: l.layoutKey }} className="min-w-0 flex-1 truncate font-medium hover:underline">{l.name}</Link>;
  return (
    <div className={card}>
      <div className="flex items-center gap-2">{link}<Badge tone="violet">{t("Mẫu")}</Badge></div>
      <div className="mt-auto flex items-center justify-between gap-2 pt-1 text-xs text-fg-subtle">
        <span>{t("Phiên bản {n}", { n: l.version })}</span><RelTime at={l.createdAt} />
      </div>
    </div>
  );
}
