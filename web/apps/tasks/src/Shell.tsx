import { useState, type CSSProperties, type ReactNode } from "react";
import { Link, Outlet, useLocation, useParams } from "@tanstack/react-router";
import { useQueryClient } from "@tanstack/react-query";
import { ArrowLeft, Bot, ClipboardList, LayoutTemplate, LineChart, FileText, Gauge, GitPullRequest, History, Home, ListTodo, LogOut, Menu, PanelLeftClose, PanelLeftOpen, Plug, Rocket, Settings, ShieldCheck, Users } from "lucide-react";
import { api } from "@copilot/client";
import { Avatar, cx, Logo, LogoMark, t, useSession } from "@copilot/ui";
import { globalLabels, globalSections, isIntegrationsAdmin, isProjectAdmin, mainSections, meLabels, meSections, moreSections, overviewLabels, overviewSections, settings, settingsLabels, settingsSections, type OverviewSection, type Section } from "./features";
import { useProjectQuery } from "./ProjectScope";
import { useViews } from "./taskData";
import { ViewNav } from "./ViewTabs";
import { ProjectSwitcher } from "./ProjectSwitcher";
import { lastViewKey, readBool, readNumber, readString, sidebarCollapsedKey, sidebarWidth, sidebarWidthKey, startResize, writeBool, writeNumber, writeString } from "./layoutStore";

const icons: Record<string, ReactNode> = {
  "": <ListTodo size={16} />, prs: <GitPullRequest size={16} />, history: <History size={16} />,
  releases: <Rocket size={16} />, settings: <Settings size={16} />,
  insights: <LineChart size={16} />, bot: <Bot size={16} />, reports: <LayoutTemplate size={16} />,
};

const overviewIcons: Record<OverviewSection, ReactNode> = {
  items: <ListTodo size={16} />, members: <Users size={16} />, performance: <Gauge size={16} />, quality: <ShieldCheck size={16} />,
  reports: <ClipboardList size={16} />, templates: <FileText size={16} />,
};

const routes = {
  "": "/p/$projectId", prs: "/p/$projectId/prs", history: "/p/$projectId/history", releases: "/p/$projectId/releases",
  settings: "/p/$projectId/settings",
  insights: "/p/$projectId/insights", bot: "/p/$projectId/bot", reports: "/p/$projectId/reports",
} as const;

const linkClass = (on: boolean) => cx("flex items-center gap-2 rounded-md px-2 py-1.5 text-sm hover:bg-surface-2 hover:text-fg", on ? "bg-surface-2 text-fg" : "text-fg-muted");

const reportRoutes = moreSections.map((s) => s.to);

function useProjectRest(projectId: string) {
  const path = useLocation({ select: (l) => l.pathname });
  const base = `/p/${projectId}`;
  return path.startsWith(base) ? path.slice(base.length).replace(/^\//, "") : "";
}

const startsWith = (rest: string, to: string) => rest === to || rest.startsWith(to + "/");

export function Shell() {
  const { me } = useSession();
  const [nav, setNav] = useState(false);
  const [width, setWidth] = useState(() => readNumber(sidebarWidthKey, sidebarWidth.def, sidebarWidth.min, sidebarWidth.max));
  const [collapsed, setCollapsed] = useState(() => readBool(sidebarCollapsedKey, false));
  const { projectId } = useParams({ strict: false });
  const path = useLocation({ select: (l) => l.pathname });
  const personal = path === "/me" || path.startsWith("/me/");
  const globalArea = path === "/settings" || path.startsWith("/settings/");
  const queries = useQueryClient();
  const logout = async () => { await api.auth.logout({}); await queries.invalidateQueries({ queryKey: ["me"] }); };
  const toggle = () => { const next = !collapsed; setCollapsed(next); writeBool(sidebarCollapsedKey, next); };
  const reset = () => { setWidth(sidebarWidth.def); writeNumber(sidebarWidthKey, sidebarWidth.def); };
  const style = { "--sidebar-w": `${collapsed ? sidebarWidth.collapsed : width}px` } as CSSProperties;
  return (
    <div className="flex h-full bg-bg text-fg">
      {nav && <div className="fixed inset-0 z-30 bg-black/40 md:hidden" onClick={() => setNav(false)} />}
      <aside style={style} className={cx("fixed inset-y-0 left-0 z-40 flex w-56 shrink-0 flex-col border-r border-line bg-surface transition-transform md:relative md:w-[var(--sidebar-w)] md:translate-x-0", nav ? "translate-x-0" : "-translate-x-full")}>
        <div className={cx("flex min-h-12 min-w-0 items-center gap-2 py-3", collapsed ? "px-4 md:flex-col md:justify-center md:gap-1 md:px-0" : "px-4")}>
          <span className="flex h-7 shrink-0 items-center"><Logo size={20} className={cx(collapsed && "md:hidden")} />{collapsed && <LogoMark size={20} className="hidden md:block" />}</span>
          <span className={cx("min-w-0 flex-1 truncate text-xs font-medium text-fg-subtle", collapsed && "md:hidden")}>{t("Các dự án")}</span>
          <button className="btn-ghost hidden h-7 w-7 shrink-0 items-center justify-center p-0 md:inline-flex" onClick={toggle} title={collapsed ? t("Mở rộng") : t("Thu gọn")} aria-label={collapsed ? t("Mở rộng") : t("Thu gọn")}>
            {collapsed ? <PanelLeftOpen size={16} /> : <PanelLeftClose size={16} />}
          </button>
        </div>
        <SidebarTop path={path} projectId={projectId} collapsed={collapsed} onPick={() => setNav(false)} />
        <nav className="flex-1 overflow-y-auto px-2" onClick={() => setNav(false)}>
          {personal ? <MeNav path={path} collapsed={collapsed} /> : globalArea ? <GlobalNav path={path} collapsed={collapsed} /> : projectId ? <ProjectNav projectId={projectId} collapsed={collapsed} /> : (
            <OverviewNav path={path} collapsed={collapsed} />
          )}
        </nav>
        {projectId && <SettingsLink projectId={projectId} collapsed={collapsed} onPick={() => setNav(false)} />}
        <div className={cx("flex items-center gap-2 border-t border-line px-3 py-2 text-xs text-fg-muted", collapsed && "md:flex-col md:px-1")}>
          <Link to="/me/$section" params={{ section: "tasks" }} onClick={() => setNav(false)} title={t("Cá nhân")}
            className={cx("flex min-w-0 flex-1 items-center gap-2 rounded-md px-1 py-1 hover:bg-surface-2 hover:text-fg", personal && "bg-surface-2 text-fg")}>
            <Avatar name={me.name} id={me.userId} size={20} />
            <span className={cx("truncate", collapsed && "md:hidden")}>{me.name}</span>
          </Link>
          <button className="btn-ghost px-2 py-1" onClick={logout} title={t("Đăng xuất")}><LogOut size={14} /></button>
        </div>
        {!collapsed && (
          <div
            className="absolute inset-y-0 -right-0.5 hidden w-1 cursor-col-resize hover:bg-accent/40 md:block"
            title={t("Kéo để đổi độ rộng")}
            onPointerDown={(e) => startResize(e, width, 1, sidebarWidth.min, sidebarWidth.max, setWidth, (w) => writeNumber(sidebarWidthKey, w))}
            onDoubleClick={reset}
          />
        )}
      </aside>
      <main className="flex min-w-0 flex-1 flex-col">
        <button className="btn-ghost m-2 self-start px-2 md:hidden" onClick={() => setNav(true)} aria-label={t("Mở menu")}><Menu size={16} /></button>
        <Outlet />
      </main>
    </div>
  );
}

function SidebarTop({ path, projectId, collapsed, onPick }: { path: string; projectId?: string; collapsed: boolean; onPick: () => void }) {
  return (
    <div className="px-2">
      <Link to="/" onClick={onPick} className={cx(linkClass(path === "/" || path === ""), "mb-2 font-medium")} title={t("Trang chủ dự án")} aria-label={t("Trang chủ dự án")}>
        <Home size={16} /><Label collapsed={collapsed}>{t("Trang chủ dự án")}</Label>
      </Link>
      {projectId && <ProjectSwitcher projectId={projectId} collapsed={collapsed} />}
    </div>
  );
}

function Label({ collapsed, children }: { collapsed: boolean; children: ReactNode }) {
  return <span className={cx("truncate", collapsed && "md:hidden")}>{children}</span>;
}

function SectionLink({ projectId, section, on, collapsed }: { projectId: string; section: Section; on: boolean; collapsed: boolean }) {
  return (
    <Link to={routes[section.to as keyof typeof routes]} params={{ projectId }} className={linkClass(on)} title={t(section.label)}>
      {icons[section.to]}<Label collapsed={collapsed}>{t(section.label)}</Label>
    </Link>
  );
}

function SettingsLink({ projectId, collapsed, onPick }: { projectId: string; collapsed: boolean; onPick: () => void }) {
  const project = useProjectQuery(projectId).data;
  const rest = useProjectRest(projectId);
  if (!project || !isProjectAdmin(project.myRole)) return null;
  return (
    <div className="border-t border-line px-2 py-1" onClick={onPick}>
      <SectionLink projectId={projectId} section={settings} on={startsWith(rest, settings.to)} collapsed={collapsed} />
    </div>
  );
}

function ProjectNav({ projectId, collapsed }: { projectId: string; collapsed: boolean }) {
  const project = useProjectQuery(projectId).data;
  const rest = useProjectRest(projectId);
  if (startsWith(rest, settings.to)) return <SettingsNav projectId={projectId} current={rest.split("/")[1] ?? "general"} collapsed={collapsed} />;
  if (reportRoutes.some((r) => startsWith(rest, r))) return <ReportNav projectId={projectId} rest={rest} collapsed={collapsed} />;
  const taskOn = rest === "" || rest.startsWith("i/") || rest.startsWith("v/");
  return <>
    {mainSections.map((s) => s.to === "" ? <TaskSection key="task" projectId={projectId} rest={rest} on={taskOn} collapsed={collapsed} admin={!!project && isProjectAdmin(project.myRole)} /> : (
      <SectionLink key={s.to} projectId={projectId} section={s} on={startsWith(rest, s.to)} collapsed={collapsed} />
    ))}
    <Link to="/p/$projectId/reports" params={{ projectId }} className={cx(linkClass(false), "mt-2")} title={t("Báo cáo")}>
      <ClipboardList size={16} /><Label collapsed={collapsed}>{t("Báo cáo")}</Label>
    </Link>
  </>;
}

function TaskSection({ projectId, rest, on, collapsed, admin }: { projectId: string; rest: string; on: boolean; collapsed: boolean; admin: boolean }) {
  const { views } = useViews(projectId);
  const stored = readString(lastViewKey(projectId));
  const last = views.find((v) => v.id === stored);
  const task = mainSections[0];
  const remember = (id: string) => writeString(lastViewKey(projectId), id);
  return <>
    {last ? (
      <Link to="/p/$projectId/v/$viewId" params={{ projectId, viewId: last.id }} className={linkClass(on)} title={t(task.label)}>
        {icons[""]}<Label collapsed={collapsed}>{t(task.label)}</Label>
      </Link>
    ) : <SectionLink projectId={projectId} section={task} on={on} collapsed={collapsed} />}
    {!collapsed && <ViewNav projectId={projectId} views={views} current={rest.startsWith("v/") ? rest.slice(2) : last?.id ?? views[0]?.id ?? ""} admin={admin} onPick={remember} />}
  </>;
}

function ReportNav({ projectId, rest, collapsed }: { projectId: string; rest: string; collapsed: boolean }) {
  return <>
    <Link to="/p/$projectId" params={{ projectId }} className="mb-1 flex items-center gap-1 px-2 py-1 text-xs text-fg-muted hover:text-fg" title={t("Về project")}><ArrowLeft size={12} /><Label collapsed={collapsed}>{t("Về project")}</Label></Link>
    <div className={cx("mb-2 flex items-center gap-2 px-2 text-sm font-semibold", collapsed && "md:hidden")}><ClipboardList size={14} />{t("Báo cáo")}</div>
    {moreSections.map((s) => <SectionLink key={s.to} projectId={projectId} section={s} on={startsWith(rest, s.to)} collapsed={collapsed} />)}
  </>;
}

function SettingsNav({ projectId, current, collapsed }: { projectId: string; current: string; collapsed: boolean }) {
  return <>
    <Link to="/p/$projectId" params={{ projectId }} className="mb-1 flex items-center gap-1 px-2 py-1 text-xs text-fg-muted hover:text-fg" title={t("Về project")}><ArrowLeft size={12} /><Label collapsed={collapsed}>{t("Về project")}</Label></Link>
    <div className={cx("mb-2 flex items-center gap-2 px-2 text-sm font-semibold", collapsed && "md:hidden")}><Settings size={14} />{t("Cài đặt project")}</div>
    {settingsSections.map((s) => (
      <Link key={s} to="/p/$projectId/settings/$section" params={{ projectId, section: s }} className={linkClass(s === current)} title={t(settingsLabels[s])}>
        {collapsed ? <span className="hidden text-xs md:inline">{t(settingsLabels[s]).slice(0, 2)}</span> : null}
        <Label collapsed={collapsed}>{t(settingsLabels[s])}</Label>
      </Link>
    ))}
  </>;
}

function OverviewNav({ path, collapsed }: { path: string; collapsed: boolean }) {
  const { me } = useSession();
  const on = (s: string) => path === `/overview/${s}` || path.startsWith(`/overview/${s}/`);
  return <>
    <div className={cx("mb-2 px-2 text-sm font-semibold", collapsed && "md:hidden")}>{t("Tổng quan")}</div>
        {overviewSections.map((s) => (
      <Link key={s} to="/overview/$section" params={{ section: s }} className={linkClass(on(s))} title={t(overviewLabels[s])}>
        {overviewIcons[s]}<Label collapsed={collapsed}>{t(overviewLabels[s])}</Label>
      </Link>
    ))}
    {isIntegrationsAdmin(me) && (
      <Link to="/settings/$section" params={{ section: "ai" }} className={linkClass(false)} title={t("Cài đặt chung")}>
        <Plug size={16} /><Label collapsed={collapsed}>{t("Cài đặt chung")}</Label>
      </Link>
    )}
  </>;
}

function GlobalNav({ path, collapsed }: { path: string; collapsed: boolean }) {
  const current = path.split("/")[2] ?? "ai";
  return <>
    <Link to="/" className="mb-1 flex items-center gap-1 px-2 py-1 text-xs text-fg-muted hover:text-fg" title={t("Về tổng quan")}><ArrowLeft size={12} /><Label collapsed={collapsed}>{t("Về tổng quan")}</Label></Link>
    <div className={cx("mb-2 flex items-center gap-2 px-2 text-sm font-semibold", collapsed && "md:hidden")}><Settings size={14} />{t("Cài đặt chung")}</div>
    {globalSections.map((s) => (
      <Link key={s} to="/settings/$section" params={{ section: s }} className={linkClass(s === current)} title={t(globalLabels[s])}>
        {collapsed ? <span className="hidden text-xs md:inline">{t(globalLabels[s]).slice(0, 2)}</span> : null}
        <Label collapsed={collapsed}>{t(globalLabels[s])}</Label>
      </Link>
    ))}
  </>;
}

function MeNav({ path, collapsed }: { path: string; collapsed: boolean }) {
  const current = path.split("/")[2] ?? "tasks";
  return <>
    <Link to="/" className="mb-1 flex items-center gap-1 px-2 py-1 text-xs text-fg-muted hover:text-fg" title={t("Quay lại")}><ArrowLeft size={12} /><Label collapsed={collapsed}>{t("Quay lại")}</Label></Link>
    <div className={cx("mb-2 px-2 text-sm font-semibold", collapsed && "md:hidden")}>{t("Cá nhân")}</div>
    {meSections.map((s) => (
      <Link key={s} to="/me/$section" params={{ section: s }} className={linkClass(s === current)} title={t(meLabels[s])}>
        {collapsed ? <span className="hidden text-xs md:inline">{t(meLabels[s]).slice(0, 2)}</span> : null}
        <Label collapsed={collapsed}>{t(meLabels[s])}</Label>
      </Link>
    ))}
  </>;
}
