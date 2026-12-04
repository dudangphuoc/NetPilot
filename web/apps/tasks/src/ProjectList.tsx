import { useState, type ReactNode } from "react";
import { useQuery } from "@tanstack/react-query";
import { Link } from "@tanstack/react-router";
import { Copy, LayoutGrid, List, Plus, Save, Star } from "lucide-react";
import { api, errorMessage, type TaskProject } from "@copilot/client";
import { Avatar, Badge, cx, Empty, ErrorBox, PageHeader, RelTime, Skeleton, t } from "@copilot/ui";
import { CreateProjectDialog } from "./CreateProjectDialog";
import { DuplicateProjectDialog } from "./DuplicateProjectDialog";
import { SaveTemplateDialog } from "./SaveTemplateDialog";
import { isProjectAdmin } from "./features";
import { readProjectsLayout, writeProjectsLayout, type ProjectsLayout } from "./layoutStore";
import { healthTone } from "./overview/portfolio";
import { ProjectAvatar } from "./ProjectAvatar";
import { toggleFavorite, useFavorites } from "./projectPrefs";

const roleLabels: Record<string, string> = { owner: "Chủ sở hữu", admin: "Quản trị", write: "Ghi", read: "Đọc" };

type Action = { kind: "duplicate" | "template"; project: TaskProject } | null;

export function ProjectList() {
  const list = useQuery({ queryKey: ["task-projects"], queryFn: () => api.tasks.listTaskProjects({ workspaceId: "" }) });
  const [creating, setCreating] = useState(false);
  const [layout, setLayout] = useState<ProjectsLayout>(readProjectsLayout);
  const [action, setAction] = useState<Action>(null);
  const favorites = useFavorites();
  const rows = sortFavorites(list.data?.projects ?? [], favorites);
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
    <div className="page">
      <div className="page-body">
        <PageHeader title={t("Các dự án")} actions={actions}>
          {t("Các project bạn được chia sẻ. Mỗi project có trường, view, workflow, kết nối và BOT riêng.")}
        </PageHeader>
        <ErrorBox error={list.error ? errorMessage(list.error) : null} />
        {list.isLoading ? <Skeleton rows={4} /> : rows.length === 0 ? <Empty>{t("Bạn chưa có project nào. Bấm Tạo project để bắt đầu.")}</Empty>
          : layout === "grid" ? (
            <div className="grid grid-cols-[repeat(auto-fill,minmax(20rem,1fr))] gap-4">
              {rows.map((p) => <ProjectCard key={p.id} project={p} favorite={favorites.includes(p.id)} onAction={onAction} />)}
            </div>
          ) : <ProjectTable rows={rows} favorites={favorites} onAction={onAction} />}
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

function ProjectCard({ project: p, favorite, onAction }: { project: TaskProject; favorite: boolean; onAction: (kind: "duplicate" | "template", project: TaskProject) => void }) {
  return (
    <div className="group relative flex h-full flex-col gap-3 rounded-xl border border-line bg-surface p-5 transition-colors hover:border-accent/50 hover:bg-surface-2">
      <div className="flex items-start gap-3">
        <ProjectAvatar id={p.id} name={p.name} projectKey={p.key} size={44} />
        <div className="min-w-0 flex-1">
          <Link to="/p/$projectId" params={{ projectId: p.id }} className="block truncate text-base font-semibold after:absolute after:inset-0 hover:underline">{p.name}</Link>
          <div className="flex items-center gap-2 text-xs text-fg-subtle"><span className="mono">{p.key}</span><span>{roleLabel(p.myRole)}</span></div>
        </div>
        <StarButton id={p.id} favorite={favorite} />
      </div>
      <div className="line-clamp-2 min-h-10 text-sm text-fg-muted">{p.shortDescription || t("Chưa có mô tả.")}</div>
      <Progress project={p} />
      <div className="flex flex-wrap items-center gap-1"><Badges project={p} /></div>
      <div className="mt-auto flex items-center justify-between gap-2 text-xs text-fg-subtle">
        <Members project={p} />
        <span className="truncate">{t("Hoạt động gần nhất")} <RelTime at={p.lastActivityAt ?? p.updatedAt} /></span>
        <div className="relative"><Actions project={p} onAction={onAction} /></div>
      </div>
    </div>
  );
}

function StarButton({ id, favorite }: { id: string; favorite: boolean }) {
  const label = favorite ? t("Bỏ ghim") : t("Ghim lên đầu");
  return (
    <button type="button" className={cx("btn-ghost relative px-1.5", favorite ? "text-amber-500" : "text-fg-subtle")} aria-label={label} title={label} aria-pressed={favorite} onClick={() => toggleFavorite(id)}>
      <Star size={16} fill={favorite ? "currentColor" : "none"} />
    </button>
  );
}

function Progress({ project: p }: { project: TaskProject }) {
  const done = Math.max(0, p.totalItems - p.openItems);
  const pct = p.totalItems > 0 ? Math.round((done * 100) / p.totalItems) : 0;
  return (
    <div className="flex flex-col gap-1">
      <div className="flex justify-between text-xs text-fg-subtle"><span>{t("{done}/{total} task xong", { done, total: p.totalItems })}</span><span className="mono">{pct}%</span></div>
      <div className="h-1.5 overflow-hidden rounded-full bg-surface-2" role="progressbar" aria-valuenow={pct} aria-valuemin={0} aria-valuemax={100}>
        <div className="h-full rounded-full bg-accent" style={{ width: `${pct}%` }} />
      </div>
    </div>
  );
}

function Members({ project: p }: { project: TaskProject }) {
  const more = p.memberCount - p.members.length;
  return (
    <div className="flex items-center" title={t("{n} thành viên", { n: p.memberCount })}>
      {p.members.map((m) => <span key={m.userId} className="-ml-1 rounded-full ring-2 ring-surface first:ml-0"><Avatar name={m.name} id={m.userId} size={22} /></span>)}
      {more > 0 && <span className="ml-1">+{more}</span>}
    </div>
  );
}

function ProjectTable({ rows, favorites, onAction }: { rows: TaskProject[]; favorites: string[]; onAction: (kind: "duplicate" | "template", project: TaskProject) => void }) {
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
              <td className="px-3 py-1.5"><div className="flex items-center gap-2"><StarButton id={p.id} favorite={favorites.includes(p.id)} /><ProjectAvatar id={p.id} name={p.name} projectKey={p.key} size={22} /><span className="mono text-xs text-fg-subtle">{p.key}</span></div></td>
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

function sortFavorites(rows: TaskProject[], favorites: string[]): TaskProject[] {
  const rank = (id: string) => { const i = favorites.indexOf(id); return i < 0 ? favorites.length : i; };
  return [...rows].sort((a, b) => rank(a.id) - rank(b.id));
}

export function roleLabel(role: string): string {
  return t(roleLabels[role] ?? "Đọc");
}
