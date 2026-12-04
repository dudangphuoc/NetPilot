import { useEffect, useRef, useState } from "react";
import { useQuery } from "@tanstack/react-query";
import { Link } from "@tanstack/react-router";
import { ChevronsUpDown, Search, Star } from "lucide-react";
import { api, type TaskProject } from "@copilot/client";
import { cx, t } from "@copilot/ui";
import { ProjectAvatar } from "./ProjectAvatar";
import { useFavorites, useRecentProjects } from "./projectPrefs";
import { useProjectQuery } from "./ProjectScope";

export function ProjectSwitcher({ projectId, collapsed }: { projectId: string; collapsed: boolean }) {
  const project = useProjectQuery(projectId).data;
  const [open, setOpen] = useState(false);
  const box = useRef<HTMLDivElement>(null);
  useEffect(() => {
    if (!open) return;
    const close = (e: MouseEvent) => { if (!box.current?.contains(e.target as Node)) setOpen(false); };
    document.addEventListener("mousedown", close);
    return () => document.removeEventListener("mousedown", close);
  }, [open]);
  return (
    <div ref={box} className="relative mb-2" onClick={(e) => e.stopPropagation()}>
      <button type="button" onClick={() => setOpen(!open)} aria-expanded={open} title={project ? `${project.key} · ${project.name}` : t("Đổi dự án")}
        className={cx("flex w-full items-center gap-2 rounded-lg border border-line bg-surface-2/60 p-2 text-left hover:border-accent/50", collapsed && "md:justify-center md:border-0 md:bg-transparent md:p-1")}>
        <ProjectAvatar id={projectId} name={project?.name ?? ""} projectKey={project?.key ?? ""} size={32} />
        <span className={cx("min-w-0 flex-1", collapsed && "md:hidden")}>
          <span className="block truncate text-sm font-semibold">{project?.name ?? "…"}</span>
          <span className="mono block truncate text-xs text-fg-subtle">{project?.key}</span>
        </span>
        <ChevronsUpDown size={14} className={cx("shrink-0 text-fg-subtle", collapsed && "md:hidden")} />
      </button>
      {open && <SwitcherMenu current={projectId} onPick={() => setOpen(false)} />}
    </div>
  );
}

function SwitcherMenu({ current, onPick }: { current: string; onPick: () => void }) {
  const list = useQuery({ queryKey: ["task-projects"], queryFn: () => api.tasks.listTaskProjects({ workspaceId: "" }) });
  const favorites = useFavorites();
  const recent = useRecentProjects();
  const [q, setQ] = useState("");
  const all = list.data?.projects ?? [];
  const needle = q.trim().toLowerCase();
  const hits = needle ? all.filter((p) => p.name.toLowerCase().includes(needle) || p.key.toLowerCase().includes(needle)) : all;
  const byId = new Map(all.map((p) => [p.id, p]));
  const recents = needle ? [] : recent.filter((id) => id !== current).map((id) => byId.get(id)).filter((p): p is TaskProject => !!p);
  return (
    <div className="absolute left-0 top-full z-50 mt-1 flex max-h-96 w-72 flex-col overflow-hidden rounded-lg border border-line bg-surface shadow-lg">
      <label className="flex items-center gap-2 border-b border-line px-2 py-1.5">
        <Search size={14} className="text-fg-subtle" />
        <input autoFocus value={q} onChange={(e) => setQ(e.target.value)} placeholder={t("Tìm dự án…")} className="min-w-0 flex-1 bg-transparent text-sm outline-none" />
      </label>
      <div className="overflow-y-auto px-1 py-1">
        {recents.length > 0 && <Group title={t("Gần đây")} rows={recents} current={current} favorites={favorites} onPick={onPick} />}
        <Group title={t("Tất cả dự án")} rows={hits} current={current} favorites={favorites} onPick={onPick} />
        {hits.length === 0 && <div className="px-2 py-3 text-sm text-fg-subtle">{list.isLoading ? "…" : t("Không có dự án khớp.")}</div>}
      </div>
      <Link to="/" onClick={onPick} className="border-t border-line px-3 py-2 text-xs text-fg-muted hover:bg-surface-2 hover:text-fg">{t("Xem mọi dự án")}</Link>
    </div>
  );
}

function Group({ title, rows, current, favorites, onPick }: { title: string; rows: TaskProject[]; current: string; favorites: string[]; onPick: () => void }) {
  if (rows.length === 0) return null;
  return <>
    <div className="px-2 pb-1 pt-2 text-[11px] font-medium uppercase text-fg-subtle">{title}</div>
    {rows.map((p) => (
      <Link key={p.id} to="/p/$projectId" params={{ projectId: p.id }} onClick={onPick}
        className={cx("flex items-center gap-2 rounded-md px-2 py-1.5 text-sm hover:bg-surface-2", p.id === current && "bg-surface-2")}>
        <ProjectAvatar id={p.id} name={p.name} projectKey={p.key} size={22} />
        <span className="min-w-0 flex-1 truncate">{p.name}</span>
        {favorites.includes(p.id) && <Star size={12} className="text-amber-500" fill="currentColor" />}
        <span className="mono text-xs text-fg-subtle">{p.key}</span>
      </Link>
    ))}
  </>;
}
