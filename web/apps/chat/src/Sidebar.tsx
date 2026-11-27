import { WorkspaceChip } from "./WorkspaceChip";
import { MyDocuments } from "./MyDocuments";
import { useState } from "react";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { Link, useNavigate } from "@tanstack/react-router";
import { BookOpen, Bot, Library, Moon, MoreHorizontal, Pin, Plus, Search, Sun } from "lucide-react";
import { Profile } from "./Profile";
import { api, type Thread } from "@copilot/client";
import { Avatar, cx, t as tr, useSession, useWorkspaceId } from "@copilot/ui";

function group(t: Thread): string {
  if (t.pinned) return "Đã ghim";
  const age = Date.now() / 1000 - Number(t.updatedAt?.seconds ?? 0);
  return age < 86400 ? "Hôm nay" : age < 7 * 86400 ? "7 ngày qua" : age < 30 * 86400 ? "30 ngày qua" : "Cũ hơn";
}
const order = ["Đã ghim", "Hôm nay", "7 ngày qua", "30 ngày qua", "Cũ hơn"];

/** Conversations: new, search by title, grouped by time, pin / rename / delete per row. */
export function Sidebar({ activeId, onNavigate }: { activeId?: string; onNavigate?: () => void }) {
  const ws = useWorkspaceId();
  const { me } = useSession();
  const [search, setSearch] = useState("");
  const [menu, setMenu] = useState<string | null>(null);
  const [profile, setProfile] = useState(false);
  const [docs, setDocs] = useState(false);
  const queries = useQueryClient();
  const navigate = useNavigate();
  const threads = useQuery({ queryKey: ["threads", ws, search], queryFn: () => api.threads.listThreads({ workspaceId: ws, search, limit: 200 }) });
  const update = useMutation({
    mutationFn: async ({ t, kind }: { t: Thread; kind: "pin" | "rename" | "delete" }) => {
      if (kind === "delete") { await api.threads.deleteThread({ threadId: t.id }); if (t.id === activeId) await navigate({ to: "/" }); return; }
      if (kind === "pin") { await api.threads.updateThread({ threadId: t.id, pinned: !t.pinned }); return; }
      const title = prompt(tr("Tên mới"), t.title);
      if (title?.trim()) await api.threads.updateThread({ threadId: t.id, title });
    },
    onSettled: () => { setMenu(null); void queries.invalidateQueries({ queryKey: ["threads"] }); },
  });
  const groups = new Map<string, Thread[]>();
  for (const t of threads.data?.threads ?? []) { const g = group(t); groups.set(g, [...(groups.get(g) ?? []), t]); }
  const theme = () => {
    const next = document.documentElement.dataset.theme === "dark" ? "light" : "dark";
    document.documentElement.dataset.theme = next;
    try { localStorage.setItem("copilot.theme", next); } catch { /* private mode */ }
  };
  const logout = async () => { await api.auth.logout({}); await queries.invalidateQueries({ queryKey: ["me"] }); };
  return (
    <div className="flex h-full flex-col">
      <div className="space-y-3 p-3">
        <a href="/" className="flex items-center gap-2 px-1 pt-1 font-semibold" title={tr("Trang giới thiệu")}>
          <span className="brand-mark grid size-8 place-items-center rounded-lg"><Bot size={17} /></span>Copilot
        </a>
        <WorkspaceChip />
        <Link to="/" onClick={onNavigate} className="btn-new"><Plus size={16} /> {tr("Cuộc trò chuyện mới")}
          <kbd className="ml-auto rounded-md bg-white/15 px-1.5 text-[10px] text-white/80">⌘K</kbd></Link>
        <div className="relative">
          <Search size={14} className="absolute left-3 top-2.5 text-fg-subtle" />
          <input className="input pl-8" placeholder={tr("Tìm theo tiêu đề")} value={search} onChange={(e) => setSearch(e.target.value)} aria-label={tr("Tìm hội thoại")} />
        </div>
      </div>
      <nav className="flex-1 overflow-y-auto px-2" aria-label={tr("Hội thoại")}>
        {order.filter((g) => groups.has(g)).map((g) => (
          <div key={g} className="mb-3">
            <div className="px-3 pb-1 pt-2 text-[11px] font-medium text-fg-subtle">{tr(g)}</div>
            {groups.get(g)!.map((t) => (
              <div key={t.id} className={cx("thread-row group flex items-center", t.id === activeId ? "active" : "hover:bg-surface-2")}>
                <Link to="/t/$threadId" params={{ threadId: t.id }} onClick={onNavigate} className={cx("flex-1 truncate px-3 py-2 text-sm", t.id === activeId ? "text-fg" : "text-fg-muted hover:text-fg")} title={t.title}>
                  {t.pinned && <Pin size={12} className="mr-1 inline text-fg-subtle" />}{t.title}
                </Link>
                {t.waiting && <span className="mr-1 h-2 w-2 shrink-0 rounded-full bg-amber-500" title={tr("Đang chờ bạn duyệt")} aria-label={tr("Đang chờ bạn duyệt")} />}
                <button className="touch-show px-1.5 text-fg-subtle opacity-0 hover:text-fg group-hover:opacity-100" onClick={() => setMenu(menu === t.id ? null : t.id)} aria-label={tr("Tuỳ chọn")}><MoreHorizontal size={16} /></button>
                {menu === t.id && (
                  <div className="absolute right-0 top-8 z-10 w-40 rounded-md border border-line bg-overlay p-1 text-sm shadow-lg">
                    <button className="block w-full rounded px-2 py-1 text-left hover:bg-surface-2" onClick={() => update.mutate({ t, kind: "pin" })}>{t.pinned ? tr("Bỏ ghim") : tr("Ghim")}</button>
                    <button className="block w-full rounded px-2 py-1 text-left hover:bg-surface-2" onClick={() => update.mutate({ t, kind: "rename" })}>{tr("Đổi tên")}</button>
                    <button className="block w-full rounded px-2 py-1 text-left text-danger hover:bg-surface-2" onClick={() => confirm(tr("Xoá hội thoại này?")) && update.mutate({ t, kind: "delete" })}>{tr("Xoá")}</button>
                  </div>
                )}
              </div>
            ))}
          </div>
        ))}
        {threads.data && threads.data.threads.length === 0 && <div className="px-3 py-2 text-sm text-fg-subtle">{search ? tr("Không thấy hội thoại.") : tr("Chưa có hội thoại — bắt đầu bằng một câu hỏi.")}</div>}
      </nav>
      <button onClick={() => setDocs(true)} className="mx-3 flex items-center gap-2 rounded-xl px-3 py-2 text-left text-xs text-fg-muted hover:bg-surface-2 hover:text-fg"><Library size={14} /> {tr("Tài liệu của tôi")}</button>
      <a href="/guide" className="mx-3 mb-2 flex items-center gap-2 rounded-xl px-3 py-2 text-xs text-fg-muted hover:bg-surface-2 hover:text-fg"><BookOpen size={14} /> {tr("Hướng dẫn dùng Chat")}</a>
      {docs && <MyDocuments onClose={() => setDocs(false)} />}
      <div className="flex items-center gap-2 border-t border-line px-3 py-3 text-sm">
        <button className="flex min-w-0 flex-1 items-center gap-2 rounded-lg px-1 py-1 text-left hover:bg-surface-2" onClick={() => setProfile(true)} aria-label={tr("Tài khoản")}>
          <Avatar name={me.name} id={me.userId} url={me.avatarUrl || undefined} size={28} />
          <span className="min-w-0"><span className="block truncate font-medium">{me.name}</span><span className="block truncate text-xs text-fg-muted">{me.jobTitle || me.email}</span></span>
        </button>
        <button className="grid size-8 place-items-center rounded-lg text-fg-muted hover:bg-surface-2 hover:text-fg" onClick={theme} aria-label={tr("Sáng / tối")}><Sun size={14} className="hidden dark:inline" /><Moon size={14} className="dark:hidden" /></button>
      </div>
      {profile && <Profile onClose={() => setProfile(false)} onLogout={logout} />}
    </div>
  );
}
