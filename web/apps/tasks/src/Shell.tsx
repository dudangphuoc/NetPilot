import { useState, type ReactNode } from "react";
import { Link, Outlet, useLocation, useParams } from "@tanstack/react-router";
import { useQueryClient } from "@tanstack/react-query";
import { ArrowLeft, BarChart3, Bot, LineChart, FileText, FolderKanban, GitPullRequest, History, ListTodo, LogOut, Menu, Rocket, Settings } from "lucide-react";
import { api } from "@copilot/client";
import { cx, LanguageSwitch, Logo, t, ThemeToggle, useSession } from "@copilot/ui";
import { isProjectAdmin, sections, settingsLabels, settingsSections } from "./features";
import { useProjectQuery } from "./ProjectScope";

const icons: Record<string, ReactNode> = {
  "": <ListTodo size={16} />, prs: <GitPullRequest size={16} />, history: <History size={16} />,
  releases: <Rocket size={16} />, templates: <FileText size={16} />, stats: <BarChart3 size={16} />, settings: <Settings size={16} />,
  insights: <LineChart size={16} />, bot: <Bot size={16} />,
};

const routes = {
  "": "/p/$projectId", prs: "/p/$projectId/prs", history: "/p/$projectId/history", releases: "/p/$projectId/releases",
  templates: "/p/$projectId/templates", stats: "/p/$projectId/stats", settings: "/p/$projectId/settings",
  insights: "/p/$projectId/insights", bot: "/p/$projectId/bot",
} as const;

const linkClass = (on: boolean) => cx("flex items-center gap-2 rounded-md px-2 py-1.5 text-sm hover:bg-surface-2 hover:text-fg", on ? "bg-surface-2 text-fg" : "text-fg-muted");

export function Shell() {
  const { me } = useSession();
  const [nav, setNav] = useState(false);
  const { projectId } = useParams({ strict: false });
  const queries = useQueryClient();
  const logout = async () => { await api.auth.logout({}); await queries.invalidateQueries({ queryKey: ["me"] }); };
  return (
    <div className="flex h-full bg-bg text-fg">
      {nav && <div className="fixed inset-0 z-30 bg-black/40 md:hidden" onClick={() => setNav(false)} />}
      <aside className={cx("fixed inset-y-0 left-0 z-40 flex w-56 shrink-0 flex-col border-r border-line bg-surface transition-transform md:static md:translate-x-0", nav ? "translate-x-0" : "-translate-x-full")}>
        <div className="flex items-center gap-2 px-4 py-3"><Logo size={20} /><span className="text-xs font-medium text-fg-subtle">{t("Task")}</span></div>
        <nav className="flex-1 overflow-y-auto px-2" onClick={() => setNav(false)}>
          {projectId ? <ProjectNav projectId={projectId} /> : (
            <Link to="/" className={linkClass(true)}><FolderKanban size={16} /><span>{t("Project")}</span></Link>
          )}
        </nav>
        <div className="flex items-center gap-2 border-t border-line px-3 py-2 text-xs text-fg-muted">
          <span className="flex-1 truncate" title={me.email}>{me.name}</span>
          <ThemeToggle />
          <LanguageSwitch />
          <button className="btn-ghost px-2 py-1" onClick={logout} title={t("Đăng xuất")}><LogOut size={14} /></button>
        </div>
      </aside>
      <main className="flex min-w-0 flex-1 flex-col">
        <button className="btn-ghost m-2 self-start px-2 md:hidden" onClick={() => setNav(true)} aria-label={t("Mở menu")}><Menu size={16} /></button>
        <Outlet />
      </main>
    </div>
  );
}

function ProjectNav({ projectId }: { projectId: string }) {
  const project = useProjectQuery(projectId).data;
  const path = useLocation({ select: (l) => l.pathname });
  const base = `/p/${projectId}`;
  const rest = path.startsWith(base) ? path.slice(base.length).replace(/^\//, "") : "";
  const active = (to: string) => to === "" ? rest === "" || rest.startsWith("i/") || rest.startsWith("v/") : rest === to || rest.startsWith(to + "/");
  const visible = sections.filter((s) => s.to !== "settings" || (project && isProjectAdmin(project.myRole)));
  if (rest === "settings" || rest.startsWith("settings/")) return <SettingsNav projectId={projectId} current={rest.split("/")[1] ?? "general"} />;
  return <>
    <Link to="/" className="mb-1 flex items-center gap-1 px-2 py-1 text-xs text-fg-muted hover:text-fg"><ArrowLeft size={12} />{t("Tất cả project")}</Link>
    <div className="mb-2 truncate px-2 text-sm font-semibold" title={project?.name}>
      {project ? <><span className="mono mr-1 text-xs text-fg-subtle">{project.key}</span>{project.name}</> : "…"}
    </div>
    {visible.map((s) => (
      <Link key={s.to} to={routes[s.to as keyof typeof routes]} params={{ projectId }} className={linkClass(active(s.to))}>
        {icons[s.to]}<span>{t(s.label)}</span>
      </Link>
    ))}
  </>;
}

function SettingsNav({ projectId, current }: { projectId: string; current: string }) {
  return <>
    <Link to="/p/$projectId" params={{ projectId }} className="mb-1 flex items-center gap-1 px-2 py-1 text-xs text-fg-muted hover:text-fg"><ArrowLeft size={12} />{t("Về project")}</Link>
    <div className="mb-2 flex items-center gap-2 px-2 text-sm font-semibold"><Settings size={14} />{t("Cài đặt project")}</div>
    {settingsSections.map((s) => (
      <Link key={s} to="/p/$projectId/settings/$section" params={{ projectId, section: s }} className={linkClass(s === current)}>
        <span>{t(settingsLabels[s])}</span>
      </Link>
    ))}
  </>;
}
