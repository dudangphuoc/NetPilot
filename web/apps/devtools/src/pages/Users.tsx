import { useState } from "react";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { Search } from "lucide-react";
import { api, errorMessage } from "@copilot/client";
import { Avatar, Badge, Card, cx, Empty, ErrorBox, PageHeader, RelTime, Skeleton, t, useSession } from "@copilot/ui";

/** Instance admins: every registered user (newest first) — when they joined, last seen, workspaces — and whether they
 * may open DevTools (self sign-up starts with Chat only). */
export function Users() {
  const { me } = useSession();
  const queries = useQueryClient();
  const [search, setSearch] = useState("");
  const [only, setOnly] = useState<"" | "chat" | "devtools">("");
  const users = useQuery({ queryKey: ["users"], queryFn: () => api.identity.listUsers({}), enabled: me.isInstanceAdmin });
  const toggle = useMutation({
    mutationFn: (x: { userId: string; devtools: boolean }) => api.identity.setUserDevtools(x),
    onSettled: () => queries.invalidateQueries({ queryKey: ["users"] }),
  });
  if (!me.isInstanceAdmin) return <Empty>{t("Chỉ quản trị viên hệ thống xem được danh sách người dùng.")}</Empty>;
  const all = users.data?.users ?? [];
  const q = search.trim().toLowerCase();
  const list = all.filter((u) => (!only || (only === "devtools") === u.devtools) && (!q || u.email.toLowerCase().includes(q) || u.name.toLowerCase().includes(q)));
  const week = all.filter((u) => Number(u.createdAt?.seconds ?? 0n) * 1000 > Date.now() - 7 * 86_400_000).length;
  return (
    <>
      <PageHeader title={t("Người dùng")}>{t("{n} tài khoản · {w} mới trong 7 ngày", { n: all.length, w: week })}</PageHeader>
      <div className="mb-3 flex shrink-0 flex-wrap items-center justify-between gap-3 border-b border-line">
        <nav className="-mb-px flex gap-4 text-sm">
          {([["", t("Tất cả")], ["chat", t("Chỉ Chat")], ["devtools", "DevTools"]] as const).map(([k, label]) => (
            <button key={k} onClick={() => setOnly(k)} className={cx("border-b-2 pb-2", only === k ? "border-primary text-fg" : "border-transparent text-fg-muted hover:text-fg")}>
              {label} <span className="text-xs tabular-nums text-fg-subtle">{k ? all.filter((u) => (k === "devtools") === u.devtools).length : all.length}</span>
            </button>
          ))}
        </nav>
        <div className="relative mb-2 w-64">
          <Search size={14} className="absolute left-2.5 top-2 text-fg-subtle" />
          <input className="input h-8 py-0 pl-8 text-sm" placeholder={t("Tìm tên, email…")} value={search} onChange={(e) => setSearch(e.target.value)} />
        </div>
      </div>
      <ErrorBox error={users.error ? errorMessage(users.error) : toggle.error ? errorMessage(toggle.error) : null} />
      <Card fill className="!p-0">
        <div className="grid grid-cols-[minmax(0,1fr)_110px_110px_90px_120px] gap-x-4 border-b border-line px-4 py-2 text-[11px] font-medium uppercase tracking-wide text-fg-subtle">
          <span>{t("Người dùng")}</span><span>{t("Ngày đăng ký")}</span><span>{t("Hoạt động")}</span><span className="text-right">Workspace</span><span className="text-right">DevTools</span>
        </div>
        <div className="min-h-0 flex-1 overflow-y-auto px-1 pb-2">
          {users.isLoading ? <div className="p-3"><Skeleton rows={6} /></div> : list.length === 0 ? <Empty>{t("Không có người dùng khớp.")}</Empty> : list.map((u) => (
            <div key={u.userId} className="grid grid-cols-[minmax(0,1fr)_110px_110px_90px_120px] items-center gap-x-4 rounded-lg px-3 py-2 hover:bg-surface-2">
              <div className="flex min-w-0 items-center gap-2.5">
                <Avatar name={u.name} id={u.userId} size={28} />
                <div className="min-w-0">
                  <div className="truncate text-sm font-medium">{u.name} {u.isInstanceAdmin && <Badge tone="violet">admin</Badge>} {u.disabledAt && <Badge tone="rose">{t("đã khoá")}</Badge>}</div>
                  <div className="truncate text-xs text-fg-muted">{u.email}</div>
                </div>
              </div>
              <span className="text-xs text-fg-muted"><RelTime at={u.createdAt} /></span>
              <span className="text-xs text-fg-muted">{u.lastSeenAt ? <RelTime at={u.lastSeenAt} /> : t("chưa đăng nhập")}</span>
              <span className="text-right text-sm tabular-nums text-fg-muted">{u.workspaces}</span>
              <span className="text-right">
                {u.isInstanceAdmin ? <span className="text-xs text-fg-subtle">{t("luôn có")}</span> : (
                  <label className="inline-flex cursor-pointer items-center gap-2 text-xs">
                    <input type="checkbox" checked={u.devtools} disabled={toggle.isPending} onChange={(e) => toggle.mutate({ userId: u.userId, devtools: e.target.checked })} />
                    {u.devtools ? t("Được vào") : t("Chỉ Chat")}
                  </label>
                )}
              </span>
            </div>
          ))}
        </div>
      </Card>
    </>
  );
}
