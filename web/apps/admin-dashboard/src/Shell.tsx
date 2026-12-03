import { useEffect, useState, type ReactNode } from "react";
import { Link, Outlet, useLocation } from "@tanstack/react-router";
import { useQuery, useQueryClient } from "@tanstack/react-query";
import { Activity, Building2, ClipboardList, IdCard, KeySquare, Bot, CheckCheck, FileText, FlaskConical, Gauge, ListChecks, BarChart3, BookOpen, Workflow, Network, KeyRound, Layers, LogOut, Menu, Search, Plug, Power, Scale, ScrollText, Shield, Sparkles, UserCog, Users, Wrench } from "lucide-react";
import { api } from "@copilot/client";
import { Empty, Logo, useCan, useSession, useWorkspaceId, t, LanguageSwitch } from "@copilot/ui";
import { CommandPalette } from "./CommandPalette";

type Item = { to: string; label: string; icon: ReactNode; perm: string };
export const groups: { title: string; items: Item[] }[] = [
  { title: "Vận hành", items: [
    { to: "/", label: "Tổng quan", icon: <Gauge size={16} />, perm: "dashboard.open" },
    { to: "/infra", label: "Hạ tầng", icon: <Network size={16} />, perm: "workspace.manage" },
    { to: "/flow", label: "Dòng dữ liệu", icon: <Workflow size={16} />, perm: "workspace.manage" },
    { to: "/sessions", label: "Sessions", icon: <Activity size={16} />, perm: "dashboard.open" },
    { to: "/approvals", label: "Duyệt", icon: <CheckCheck size={16} />, perm: "gov.approve" },
    { to: "/kill-switch", label: "Sự cố & kill-switch", icon: <Power size={16} />, perm: "gov.write" },
  ] },
  { title: "Cấu hình", items: [
    { to: "/environments", label: "Môi trường", icon: <Layers size={16} />, perm: "workspace.manage" },
    { to: "/providers", label: "Providers & key", icon: <Plug size={16} />, perm: "provider.write" },
    { to: "/agents", label: "Agents", icon: <Bot size={16} />, perm: "agent.write" },
    { to: "/knowledge", label: "Tri thức", icon: <BookOpen size={16} />, perm: "knowledge.manage" },
    { to: "/tools", label: "Tools & MCP", icon: <Wrench size={16} />, perm: "tool.write" },
    { to: "/policies", label: "Policies", icon: <Shield size={16} />, perm: "gov.write" },
    { to: "/members", label: "Thành viên & key", icon: <Users size={16} />, perm: "member.manage" },
    { to: "/profile", label: "Hồ sơ trợ lý", icon: <IdCard size={16} />, perm: "workspace.read" },
    { to: "/tasks", label: "Task", icon: <ClipboardList size={16} />, perm: "tasks.admin" },
  ] },
  { title: "Quản trị hệ thống", items: [
    { to: "/workspaces", label: "Workspace", icon: <Building2 size={16} />, perm: "instance" },
    { to: "/users", label: "Người dùng", icon: <UserCog size={16} />, perm: "instance" },
    { to: "/roles", label: "Vai trò & quyền", icon: <KeySquare size={16} />, perm: "instance" },
  ] },
  { title: "Dựng & thử", items: [
    { to: "/playground", label: "Playground", icon: <Sparkles size={16} />, perm: "agent.write" },
    { to: "/evals", label: "Evals", icon: <ListChecks size={16} />, perm: "agent.write" },
    { to: "/decision", label: "Decision playground", icon: <Scale size={16} />, perm: "agent.write" },
  ] },
  { title: "Quan sát", items: [
    { to: "/usage", label: "Usage & token", icon: <BarChart3 size={16} />, perm: "dashboard.open" },
    { to: "/audit", label: "Audit", icon: <ScrollText size={16} />, perm: "gov.write" },
  ] },
];

export function Shell() {
  const { me } = useSession();
  const anyRole = me.workspaces.some((w) => w.permissions.includes("dashboard.open") || w.permissions.includes("*"));
  return me.isInstanceAdmin || (me.adminDashboard && anyRole) ? <Main /> : <ChatOnly />;
}

function allowed(perm: string, can: (p: string) => boolean, admin: boolean) {
  return perm === "instance" ? admin : can(perm);
}

function ChatOnly() {
  const queries = useQueryClient();
  const { me } = useSession();
  return (
    <div className="grid h-full place-items-center p-6">
      <div className="max-w-md space-y-3 rounded-xl border border-line bg-surface p-6 text-center">
        <FlaskConical size={28} className="mx-auto text-primary" />
        <h1 className="text-lg font-semibold">{t("Admin Dashboard dành cho người vận hành")}</h1>
        <p className="text-sm text-fg-muted">{t("Tài khoản {email} dùng Chat. Cần Admin Dashboard? Nhờ quản trị viên cấp quyền.", { email: me.email })}</p>
        <div className="flex justify-center gap-2">
          <a className="btn-primary" href="/chat/">{t("Mở Chat")}</a>
          <button className="btn-ghost" onClick={async () => { await api.auth.logout({}); await queries.invalidateQueries({ queryKey: ["me"] }); }}>{t("Đăng xuất")}</button>
        </div>
      </div>
    </div>
  );
}

function Main() {
  const { me, workspace, setWorkspace } = useSession();
  const ws = useWorkspaceId();
  const can = useCan();
  const path = useLocation({ select: (l) => l.pathname });
  const page = groups.flatMap((g) => g.items).find((i) => (i.to === "/" ? path === "/" : path === i.to || path.startsWith(i.to + "/")));
  const queries = useQueryClient();
  const [nav, setNav] = useState(false);
  useEffect(() => setNav(false), [path]);
  const pending = useQuery({ queryKey: ["approvals", ws, "pending"], queryFn: () => api.runs.listApprovals({ workspaceId: ws }), enabled: !!ws && can("gov.approve"), refetchInterval: 5000 });
  const logout = async () => {
    await api.auth.logout({});
    await queries.invalidateQueries({ queryKey: ["me"] });
  };
  return (
    <div className="flex h-full">
      {nav && <div className="fixed inset-0 z-30 bg-black/40 md:hidden" onClick={() => setNav(false)} />}
      <aside className={`fixed inset-y-0 left-0 z-40 flex w-60 shrink-0 flex-col border-r border-line bg-surface transition-transform md:static md:translate-x-0 ${nav ? "translate-x-0" : "-translate-x-full"}`}>
        <div className="flex items-center gap-2 px-4 py-3 text-fg"><Logo size={20} /><span className="text-xs font-medium text-fg-subtle">Admin</span></div>
        <div className="px-3 pb-3">
          <button className="mb-2 flex w-full items-center gap-2 rounded-md border border-line px-2 py-1.5 text-left text-xs text-fg-muted hover:text-fg"
            onClick={() => window.dispatchEvent(new KeyboardEvent("keydown", { key: "k", metaKey: true }))}>
            <Search size={13} /><span className="flex-1">{t("Tìm nhanh")}</span><kbd className="rounded border border-line px-1 text-[10px]">⌘K</kbd>
          </button>
          <select className="input" value={workspace?.workspaceId ?? ""} onChange={(e) => setWorkspace(e.target.value)} aria-label="Workspace">
            {me.workspaces.map((w) => <option key={w.workspaceId} value={w.workspaceId}>{w.name} · {w.role}</option>)}
          </select>
        </div>
        <nav className="flex-1 overflow-y-auto px-2">
          {groups.map((g) => ({ ...g, items: g.items.filter((i) => allowed(i.perm, can, me.isInstanceAdmin)) })).filter((g) => g.items.length > 0).map((g) => (
            <div key={t(g.title)} className="mb-3">
              <div className="px-2 pb-1 text-[11px] font-semibold uppercase tracking-wide text-fg-subtle">{t(g.title)}</div>
              {g.items.map((i) => (
                <Link key={i.to} to={i.to} activeOptions={{ exact: i.to === "/" }}
                  className="flex items-center gap-2 rounded-md px-2 py-1.5 text-sm text-fg-muted hover:bg-surface-2 hover:text-fg"
                  activeProps={{ className: "bg-surface-2 !text-fg" }}>
                  {i.icon}<span className="flex-1">{t(i.label)}</span>
                  {i.to === "/approvals" && (pending.data?.approvals.length ?? 0) > 0 && <span className="badge bg-amber-100 text-amber-700">{pending.data!.approvals.length}</span>}
                </Link>
              ))}
            </div>
          ))}
        </nav>
        <div className="flex items-center gap-2 border-t border-line px-3 py-2 text-xs text-fg-muted">
          <KeyRound size={14} /><span className="flex-1 truncate" title={me.email}>{me.name}</span>
          <LanguageSwitch />
          <button className="btn-ghost px-2 py-1" onClick={logout} title={t("Đăng xuất")}><LogOut size={14} /></button>
        </div>
      </aside>
      {ws && <CommandPalette />}
      <main className="flex min-w-0 flex-1 flex-col overflow-y-auto p-4 md:p-6">
        <div className="-mx-4 -mt-4 mb-4 flex items-center gap-2 border-b border-line px-4 py-2 md:hidden">
          <button className="btn-ghost px-2 py-1" onClick={() => setNav(true)} aria-label={t("Mở menu")}><Menu size={16} /></button>
          <Logo size={18} /><span className="truncate text-sm text-fg-muted">{page ? t(page.label) : ""}</span>
        </div>
        {!ws ? <div className="text-fg-muted"><FileText size={16} className="inline" /> {t("Tài khoản chưa thuộc workspace nào.")}</div>
          : page && !allowed(page.perm, can, me.isInstanceAdmin) ? <Empty>{t("Vai trò {role} ở workspace này không mở được trang này.", { role: workspace?.role ?? "" })}</Empty>
          : <Outlet />}
      </main>
    </div>
  );
}
