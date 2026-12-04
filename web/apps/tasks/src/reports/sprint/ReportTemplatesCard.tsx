import { useState } from "react";
import { Link, useNavigate } from "@tanstack/react-router";
import { Copy, FilePlus, Trash2 } from "lucide-react";
import { errorMessage, type ReportTemplate } from "@copilot/client";
import { Badge, Card, ConfirmDialog, Empty, ErrorBox, RelTime, Skeleton, t } from "@copilot/ui";
import { builtinConfig, builtinKinds, isKind, kindLabels, parseConfig, type TemplateKind } from "./sprintTypes";
import { useDeleteReportTemplate, useReportTemplates, useSaveTemplate } from "./useReportTemplate";

const grid = "grid grid-cols-[repeat(auto-fill,minmax(16rem,1fr))] gap-3";
const card = "flex h-full flex-col gap-1 rounded-xl border border-line bg-surface p-4";

const kindHints: Record<TemplateKind, string> = {
  sprint: "Tổng quan, đã release, chưa release kèm lý do, chuyển sprint, rủi ro.",
  weekly: "Tổng quan, task theo người làm, rủi ro.",
  release_notes: "Task đã release theo phiên bản.",
};

export function ReportTemplatesCard() {
  const list = useReportTemplates();
  const save = useSaveTemplate();
  const remove = useDeleteReportTemplate();
  const navigate = useNavigate();
  const [deleting, setDeleting] = useState<ReportTemplate | null>(null);
  const open = (id: string) => void navigate({ to: "/overview/report-templates/$templateId", params: { templateId: id } });
  const create = (kind: TemplateKind, name: string, config = builtinConfig(kind)) =>
    save.mutate({ id: "", kind, name, config }, { onSuccess: (r) => r.template && open(r.template.id) });
  const rows = list.data?.templates ?? [];
  const error = list.error ?? save.error ?? remove.error;
  return (
    <Card title={t("Mẫu báo cáo")}>
      <ErrorBox error={error ? errorMessage(error) : null} />
      <div className={grid}>
        {builtinKinds.map((k) => (
          <div key={k} className={card}>
            <div className="flex items-center gap-2">
              <Link to="/overview/report-templates/$templateId" params={{ templateId: k }} className="min-w-0 flex-1 truncate font-medium hover:underline">{t(kindLabels[k])}</Link>
              <Badge tone="violet">{t("Có sẵn")}</Badge>
            </div>
            <div className="line-clamp-2 text-xs text-fg-muted">{t(kindHints[k])}</div>
            <button className="btn-ghost mt-auto self-start" disabled={save.isPending} onClick={() => create(k, t(kindLabels[k]))}><FilePlus size={14} />{t("Tạo từ mẫu")}</button>
          </div>
        ))}
      </div>
      <div className="mt-3">
        {list.isLoading ? <Skeleton rows={2} /> : rows.length === 0 ? <Empty>{t("Chưa có mẫu báo cáo của bạn.")}</Empty> : (
          <div className={grid}>{rows.map((r) => <UserTemplate key={r.id} row={r} busy={save.isPending}
            onCopy={() => { const k = isKind(r.kind) ? r.kind : "sprint"; create(k, t("{name} (bản sao)", { name: r.name }), parseConfig(k, r.configJson)); }}
            onDelete={() => setDeleting(r)} />)}</div>
        )}
      </div>
      {deleting && (
        <ConfirmDialog title={t("Xoá mẫu {name}?", { name: deleting.name })} action={t("Xoá")} busy={remove.isPending}
          onConfirm={() => { remove.mutate(deleting.id); setDeleting(null); }} onClose={() => setDeleting(null)}>
          {t("Báo cáo đã xuất và snapshot giữ nguyên.")}
        </ConfirmDialog>
      )}
    </Card>
  );
}

function UserTemplate({ row, busy, onCopy, onDelete }: { row: ReportTemplate; busy: boolean; onCopy: () => void; onDelete: () => void }) {
  return (
    <div className={card}>
      <div className="flex items-center gap-2">
        <Link to="/overview/report-templates/$templateId" params={{ templateId: row.id }} className="min-w-0 flex-1 truncate font-medium hover:underline">{row.name}</Link>
        <button type="button" className="btn-ghost h-6 px-1.5 text-fg-muted" disabled={busy} aria-label={t("Nhân bản")} title={t("Nhân bản")} onClick={onCopy}><Copy size={13} /></button>
        <button type="button" className="btn-ghost h-6 px-1.5 text-fg-muted" aria-label={t("Xoá mẫu")} title={t("Xoá mẫu")} onClick={onDelete}><Trash2 size={13} /></button>
      </div>
      <div className="mt-auto flex items-center justify-between gap-2 pt-1 text-xs text-fg-subtle">
        <span>{isKind(row.kind) ? t(kindLabels[row.kind]) : row.kind}</span><RelTime at={row.updatedAt} />
      </div>
    </div>
  );
}
