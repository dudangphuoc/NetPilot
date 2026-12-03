import { useState, type ReactNode } from "react";
import { Link, Outlet, useLocation } from "@tanstack/react-router";
import { useQueryClient } from "@tanstack/react-query";
import { BarChart3, FileText, GitPullRequest, History, ListTodo, LogOut, Menu, Rocket, Settings } from "lucide-react";
import { api, errorMessage } from "@copilot/client";
import { cx, ErrorBox, LanguageSwitch, Logo, Skeleton, t, ThemeToggle, useSession } from "@copilot/ui";
import { usePolicies, type FeatureKey } from "./features";

const icons: Record<string, ReactNode> = {
  "/": <ListTodo size={16} />, "/prs": <GitPullRequest size={16} />, "/history": <History size={16} />,
  "/releases": <Rocket size={16} />, "/templates": <FileText size={16} />, "/stats": <BarChart3 size={16} />,
  "/settings": <Settings size={16} />,
};

export function Shell() {
  const { me, workspace, setWorkspace } = useSession();
  const { query, on, visible } = usePolicies();
  const [nav, setNav] = useState(false);
  const path = useLocation({ select: (l) => l.pathname });
  const active = (to: string) => to === "/" ? path === "/" || path.startsWith("/i/") : path === to || path.startsWith(to + "/");
  const queries = useQueryClient();
  const logout = async () => { await api.auth.logout({}); await queries.invalidateQueries({ queryKey: ["me"] }); };
  return (
    <div className="flex h-full bg-bg text-fg">
      {nav && <div className="fixed inset-0 z-30 bg-black/40 md:hidden" onClick={() => setNav(false)} />}
      <aside className={cx("fixed inset-y-0 left-0 z-40 flex w-56 shrink-0 flex-col border-r border-line bg-surface transition-transform md:static md:translate-x-0", nav ? "translate-x-0" : "-translate-x-full")}>
        <div className="flex items-center gap-2 px-4 py-3"><Logo size={20} /><span className="text-xs font-medium text-fg-subtle">{t("Task")}</span></div>
        <div className="px-3 pb-3">
          <select className="input" value={workspace?.workspaceId ?? ""} onChange={(e) => setWorkspace(e.target.value)} aria-label={t("Chọn workspace")}>
            {me.workspaces.map((w) => <option key={w.workspaceId} value={w.workspaceId}>{w.name}</option>)}
          </select>
        </div>
        <nav className="flex-1 overflow-y-auto px-2">
          {visible.map((s) => (
            <Link key={s.to} to={s.to} onClick={() => setNav(false)}
              className={cx("flex items-center gap-2 rounded-md px-2 py-1.5 text-sm hover:bg-surface-2 hover:text-fg", active(s.to) ? "bg-surface-2 text-fg" : "text-fg-muted")}>
              {icons[s.to]}<span>{t(s.label)}</span>
            </Link>
          ))}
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
        {query.isLoading ? <div className="p-6"><Skeleton /></div>
          : query.error ? <div className="p-6"><ErrorBox error={errorMessage(query.error)} /></div>
          : !on("tasks") ? <Disabled />
          : <Outlet />}
      </main>
    </div>
  );
}

export function FeatureGate({ feature, children }: { feature: FeatureKey; children: ReactNode }) {
  const { on } = usePolicies();
  if (on(feature)) return <>{children}</>;
  return (
    <div className="grid flex-1 place-items-center p-6">
      <div className="max-w-md rounded-xl border border-line bg-surface p-6 text-center text-sm text-fg-muted">{t("Tính năng này chưa bật cho workspace này.")}</div>
    </div>
  );
}

function Disabled() {
  return (
    <div className="grid flex-1 place-items-center p-6">
      <div className="max-w-md space-y-2 rounded-xl border border-line bg-surface p-6 text-center">
        <h1 className="font-semibold">{t("Quản lý task chưa bật cho workspace này")}</h1>
        <p className="text-sm text-fg-muted">{t("Quản trị viên bật ở Admin Dashboard → Task.")}</p>
      </div>
    </div>
  );
}
