import { useState, type ReactNode } from "react";
import { useQuery } from "@tanstack/react-query";
import { Link } from "@tanstack/react-router";
import { Copy, LayoutGrid, List, Plus, Save } from "lucide-react";
import { api, errorMessage, type TaskProject } from "@copilot/client";
import { Badge, cx, Empty, ErrorBox, PageHeader, RelTime, Skeleton, t } from "@copilot/ui";
import { CreateProjectDialog } from "./CreateProjectDialog";
import { DuplicateProjectDialog } from "./DuplicateProjectDialog";
import { SaveTemplateDialog } from "./SaveTemplateDialog";
import { isProjectAdmin } from "./features";
import { readProjectsLayout, writeProjectsLayout, type ProjectsLayout } from "./layoutStore";
import { healthTone } from "./overview/portfolio";

const roleLabels: Record<string, string> = { owner: "Chủ sở hữu", admin: "Quản trị", write: "Ghi", read: "Đọc" };

type Action = { kind: "duplicate" | "template"; project: TaskProject } | null;

export function ProjectList() {
  const list = useQuery({ queryKey: ["task-projects"], queryFn: () => api.tasks.listTaskProjects({ workspaceId: "" }) });
  const [creating, setCreating] = useState(false);
  const [layout, setLayout] = useState<ProjectsLayout>(readProjectsLayout);
  const [action, setAction] = useState<Action>(null);
  const rows = list.data?.projects ?? [];
  const pick = (value: ProjectsLayout) => { setLayout(value); writeProjectsLayout(value); };
  const actions = <>
    <div className="flex items-center rounded-md border border-line">
      <LayoutButton active={layout === "grid"} label={t("Lưới")} onClick={() => pick("grid")}><LayoutGrid size={14} /></LayoutButton>
      <LayoutButton active={layout === "list"} label={t("Danh sách")} onClick={() => pick("list")}><List size={14} /></LayoutButton>
    </div>
    <button className="btn-primary" onClick={() => setCreating(true)}><Plus size={14} />{t("Tạo project")}</button>
  </>;
  const onAction = (kind: "duplicate" | "template", project: TaskProject) => setAction({ kind, project });
  return (
    <div className="min-h-0 flex-1 overflow-y-auto p-4">
      <div className="flex flex-col gap-4">
        <PageHeader title={t("Project")} actions={actions}>
          {t("Các project bạn được chia sẻ. Mỗi project có trường, view, workflow, kết nối và BOT riêng.")}
        </PageHeader>
        <ErrorBox error={list.error ? errorMessage(list.error) : null} />
        {list.isLoading ? <Skeleton rows={4} /> : rows.length === 0 ? <Empty>{t("Bạn chưa có project nào. Bấm Tạo project để bắt đầu.")}</Empty>
          : layout === "grid" ? (
            <div className="grid grid-cols-[repeat(auto-fill,minmax(16rem,1fr))] gap-3">
              {rows.map((p) => <ProjectCard key={p.id} project={p} onAction={onAction} />)}
            </div>
          ) : <ProjectTable rows={rows} onAction={onAction} />}
      </div>
      {creating && <CreateProjectDialog onClose={() => setCreating(false)} />}
      {action?.kind === "duplicate" && <DuplicateProjectDialog project={action.project} onClose={() => setAction(null)} />}
      {action?.kind === "template" && <SaveTemplateDialog project={action.project} onClose={() => setAction(null)} />}
    </div>
  );
}

function LayoutButton({ active, label, onClick, children }: { active: boolean; label: string; onClick: () => void; children: ReactNode }) {
  return (
    <button type="button" aria-label={label} title={label} aria-pressed={active} onClick={onClick}
      className={cx("flex h-8 w-8 items-center justify-center first:rounded-l-md last:rounded-r-md", active ? "bg-surface-2 text-fg" : "text-fg-subtle hover:bg-surface-2")}>
      {children}
    </button>
  );
}

function Badges({ project: p }: { project: TaskProject }) {
  return <>
    {p.health && <Badge tone={healthTone(p.health)}>{p.health}</Badge>}
    {p.published && <Badge tone="sky">{t("Công khai")}</Badge>}
    {p.closedAt && <Badge tone="amber">{t("Đã đóng")}</Badge>}
  </>;
}

function Actions({ project, onAction }: { project: TaskProject; onAction: (kind: "duplicate" | "template", project: TaskProject) => void }) {
  if (!isProjectAdmin(project.myRole)) return null;
  return (
    <div className="flex items-center gap-1">
      <button type="button" className="btn-ghost px-1.5" aria-label={t("Nhân bản")} title={t("Nhân bản")} onClick={() => onAction("duplicate", project)}><Copy size={14} /></button>
      <button type="button" className="btn-ghost px-1.5" aria-label={t("Lưu thành mẫu")} title={t("Lưu thành mẫu")} onClick={() => onAction("template", project)}><Save size={14} /></button>
    </div>
  );
}

function ProjectCard({ project: p, onAction }: { project: TaskProject; onAction: (kind: "duplicate" | "template", project: TaskProject) => void }) {
  return (
    <div className="flex h-full flex-col gap-1 rounded-xl border border-line bg-surface p-4 hover:bg-surface-2">
      <div className="flex items-center gap-2">
        <span className="mono text-xs text-fg-subtle">{p.key}</span>
        <Link to="/p/$projectId" params={{ projectId: p.id }} className="min-w-0 flex-1 truncate font-medium hover:underline">{p.name}</Link>
        <Badge>{roleLabel(p.myRole)}</Badge>
      </div>
      {p.shortDescription && <div className="line-clamp-2 text-sm text-fg-muted">{p.shortDescription}</div>}
      <div className="flex flex-wrap items-center gap-1"><Badges project={p} /></div>
      <div className="mt-auto flex items-center justify-between gap-2 pt-1 text-xs text-fg-subtle">
        <span>{t("{n} task mở", { n: p.openItems })} · <RelTime at={p.createdAt} /></span>
        <Actions project={p} onAction={onAction} />
      </div>
    </div>
  );
}

function ProjectTable({ rows, onAction }: { rows: TaskProject[]; onAction: (kind: "duplicate" | "template", project: TaskProject) => void }) {
  return (
    <div className="overflow-x-auto rounded-lg border border-line">
      <table className="w-full text-sm">
        <thead className="bg-surface-2 text-xs text-fg-muted">
          <tr>
            <th className="px-3 py-2 text-left">{t("Key")}</th>
            <th className="px-3 py-2 text-left">{t("Tên")}</th>
            <th className="px-3 py-2 text-left">{t("Mô tả")}</th>
            <th className="px-3 py-2 text-left">{t("Vai trò")}</th>
            <th className="px-3 py-2 text-left">{t("Ngày tạo")}</th>
            <th className="px-3 py-2 text-right">{t("Task mở")}</th>
            <th className="px-3 py-2 text-left">{t("Trạng thái")}</th>
            <th className="px-3 py-2" />
          </tr>
        </thead>
        <tbody>
          {rows.map((p) => (
            <tr key={p.id} className="border-t border-line hover:bg-surface-2/40">
              <td className="mono px-3 py-1.5 text-xs text-fg-subtle">{p.key}</td>
              <td className="px-3 py-1.5"><Link to="/p/$projectId" params={{ projectId: p.id }} className="font-medium hover:underline">{p.name}</Link></td>
              <td className="max-w-md truncate px-3 py-1.5 text-fg-muted">{p.shortDescription}</td>
              <td className="px-3 py-1.5">{roleLabel(p.myRole)}</td>
              <td className="px-3 py-1.5 text-xs text-fg-subtle"><RelTime at={p.createdAt} /></td>
              <td className="mono px-3 py-1.5 text-right">{p.openItems}</td>
              <td className="px-3 py-1.5"><div className="flex flex-wrap gap-1"><Badges project={p} /></div></td>
              <td className="px-3 py-1.5"><Actions project={p} onAction={onAction} /></td>
            </tr>
          ))}
        </tbody>
      </table>
    </div>
  );
}

export function roleLabel(role: string): string {
  return t(roleLabels[role] ?? "Đọc");
}
