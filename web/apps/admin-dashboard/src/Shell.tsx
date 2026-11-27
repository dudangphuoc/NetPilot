import type { ReactNode } from "react";
import { Link, Outlet } from "@tanstack/react-router";
import { useQuery, useQueryClient } from "@tanstack/react-query";
import { Activity, Building2, LayoutDashboard, Bot, CheckCheck, FileText, FlaskConical, Gauge, ListChecks, BarChart3, BookOpen, Workflow, Network, KeyRound, Layers, LogOut, Search, Plug, Power, Scale, ScrollText, Shield, Sparkles, UserCog, Users, Wrench } from "lucide-react";
import { api } from "@copilot/client";
import { useSession, useWorkspaceId, t, LanguageSwitch } from "@copilot/ui";
import { CommandPalette } from "./CommandPalette";

type Item = { to: string; label: string; icon: ReactNode };
export const groups: { title: string; items: Item[] }[] = [
  { title: "Vận hành", items: [
    { to: "/", label: "Tổng quan", icon: <Gauge size={16} /> },
    { to: "/infra", label: "Hạ tầng", icon: <Network size={16} /> },
    { to: "/flow", label: "Dòng dữ liệu", icon: <Workflow size={16} /> },
    { to: "/sessions", label: "Sessions", icon: <Activity size={16} /> },
    { to: "/approvals", label: "Duyệt", icon: <CheckCheck size={16} /> },
    { to: "/kill-switch", label: "Sự cố & kill-switch", icon: <Power size={16} /> },
  ] },
  { title: "Cấu hình", items: [
    { to: "/environments", label: "Môi trường", icon: <Layers size={16} /> },
    { to: "/providers", label: "Providers & key", icon: <Plug size={16} /> },
    { to: "/agents", label: "Agents", icon: <Bot size={16} /> },
    { to: "/knowledge", label: "Tri thức", icon: <BookOpen size={16} /> },
    { to: "/tools", label: "Tools & MCP", icon: <Wrench size={16} /> },
    { to: "/policies", label: "Policies", icon: <Shield size={16} /> },
    { to: "/members", label: "Thành viên & key", icon: <Users size={16} /> },
  ] },
  { title: "Quản trị hệ thống", items: [
    { to: "/workspaces", label: "Workspace", icon: <Building2 size={16} /> },
    { to: "/users", label: "Người dùng", icon: <UserCog size={16} /> },
  ] },
  { title: "Dựng & thử", items: [
    { to: "/playground", label: "Playground", icon: <Sparkles size={16} /> },
    { to: "/evals", label: "Evals", icon: <ListChecks size={16} /> },
    { to: "/decision", label: "Decision playground", icon: <Scale size={16} /> },
  ] },
  { title: "Quan sát", items: [
    { to: "/usage", label: "Usage & token", icon: <BarChart3 size={16} /> },
    { to: "/audit", label: "Audit", icon: <ScrollText size={16} /> },
  ] },
];

export function Shell() {
  const { me } = useSession();
  return me.adminDashboard ? <Main /> : <ChatOnly />;
}

/** Self sign-up users (C-38) work in Chat; Admin Dashboard opens once an instance admin allows them. */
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
  const queries = useQueryClient();
  const pending = useQuery({ queryKey: ["approvals", ws, "pending"], queryFn: () => api.runs.listApprovals({ workspaceId: ws }), enabled: !!ws, refetchInterval: 5000 });
  const logout = async () => {
    await api.auth.logout({});
    await queries.invalidateQueries({ queryKey: ["me"] });
  };
  return (
    <div className="flex h-full">
      <aside className="flex w-60 shrink-0 flex-col border-r border-line bg-surface">
        <div className="flex items-center gap-2 px-4 py-3 font-semibold"><span className="grid size-7 place-items-center rounded-lg bg-gradient-to-b from-violet-400 to-violet-700 text-white"><LayoutDashboard size={15} /></span> Copilot Admin</div>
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
          {groups.filter((g) => g.title !== "Quản trị hệ thống" || me.isInstanceAdmin).map((g) => (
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
      <main className="flex min-w-0 flex-1 flex-col overflow-y-auto p-6">
        {ws ? <Outlet /> : <div className="text-fg-muted"><FileText size={16} className="inline" /> {t("Tài khoản chưa thuộc workspace nào.")}</div>}
      </main>
    </div>
  );
}
