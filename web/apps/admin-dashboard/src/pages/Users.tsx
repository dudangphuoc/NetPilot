import { useState } from "react";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { Check, KeyRound, Lock, LogOut, Plus, Search, Trash2, Unlock, UserMinus, X } from "lucide-react";
import { api, errorMessage, type Membership, type UserSummary } from "@copilot/client";
import { useRoles } from "./roleLabels";
import { Avatar, Badge, Card, ConfirmDialog, cx, Empty, ErrorBox, Field, PageHeader, RelTime, Sheet, Skeleton, t, useSession } from "@copilot/ui";

type Filter = "" | "pending" | "active" | "offboarded" | "chat" | "admin" | "disabled";

export function Users() {
  const { me } = useSession();
  const [search, setSearch] = useState("");
  const [filter, setFilter] = useState<Filter>("");
  const [open, setOpen] = useState<string | "new" | null>(null);
  const users = useQuery({ queryKey: ["users"], queryFn: () => api.identity.listUsers({}), enabled: me.isInstanceAdmin });
  const inactive = useQuery({ queryKey: ["users-inactive"], queryFn: () => api.identity.listInactiveUsers({ days: 30 }), enabled: me.isInstanceAdmin });
  const idle = new Map((inactive.data?.users ?? []).map((u) => [u.userId, u.inactiveDays]));
  if (!me.isInstanceAdmin) return <Empty>{t("Chỉ quản trị viên hệ thống xem được danh sách người dùng.")}</Empty>;
  const all = users.data?.users ?? [];
  const match = (u: UserSummary, f: Filter) =>
    f === "" ? true : f === "pending" || f === "active" || f === "offboarded" ? (u.status || "active") === f
      : f === "disabled" ? !!u.disabledAt && u.status !== "offboarded" : !u.disabledAt && (f === "admin" ? u.adminDashboard : !u.adminDashboard);
  const q = search.trim().toLowerCase();
  const list = all.filter((u) => match(u, filter) && (!q || u.email.toLowerCase().includes(q) || u.name.toLowerCase().includes(q)));
  const week = all.filter((u) => Number(u.createdAt?.seconds ?? 0n) * 1000 > Date.now() - 7 * 86_400_000).length;
  const tabs: [Filter, string][] = [["", t("Tất cả")], ["pending", t("Chờ duyệt")], ["active", t("Hoạt động")], ["offboarded", t("Đã nghỉ")],
    ["admin", "Admin Dashboard"], ["chat", t("Chỉ Chat")], ["disabled", t("Đã khoá")]];
  return (
    <>
      <PageHeader title={t("Người dùng")} actions={<button className="btn-primary" onClick={() => setOpen("new")}><Plus size={14} /> {t("Thêm người dùng")}</button>}>
        {t("{n} tài khoản · {w} mới trong 7 ngày", { n: all.length, w: week })}
      </PageHeader>
      <div className="mb-3 flex flex-wrap items-center justify-between gap-3 border-b border-line">
        <nav className="-mb-px flex gap-4 text-sm">
          {tabs.map(([k, label]) => (
            <button key={k} onClick={() => setFilter(k)} className={cx("border-b-2 pb-2", filter === k ? "border-primary text-fg" : "border-transparent text-fg-muted hover:text-fg")}>
              {label} <span className="text-xs tabular-nums text-fg-subtle">{all.filter((u) => match(u, k)).length}</span>
            </button>
          ))}
        </nav>
        <div className="relative mb-2 w-64">
          <Search size={14} className="absolute left-2.5 top-2 text-fg-subtle" />
          <input className="input h-8 py-0 pl-8 text-sm" placeholder={t("Tìm tên, email…")} value={search} onChange={(e) => setSearch(e.target.value)} />
        </div>
      </div>
      <ErrorBox error={users.error ? errorMessage(users.error) : null} />
      <Card className="!p-0">
        <div className="grid grid-cols-[minmax(0,1fr)_120px_120px_90px_130px] gap-x-4 border-b border-line px-4 py-2 text-[11px] font-medium uppercase tracking-wide text-fg-subtle">
          <span>{t("Người dùng")}</span><span>{t("Ngày đăng ký")}</span><span>{t("Hoạt động")}</span><span className="text-right">Workspace</span><span className="text-right">{t("Quyền")}</span>
        </div>
        <div className="p-1">
          {users.isLoading ? <div className="p-3"><Skeleton rows={6} /></div> : list.length === 0 ? <Empty>{t("Không có người dùng khớp.")}</Empty> : list.map((u) => (
            <button key={u.userId} onClick={() => setOpen(u.userId)}
              className={cx("grid w-full grid-cols-[minmax(0,1fr)_120px_120px_90px_130px] items-center gap-x-4 rounded-lg px-3 py-2 text-left hover:bg-surface-2", u.disabledAt && "opacity-60")}>
              <div className="flex min-w-0 items-center gap-2.5">
                <Avatar name={u.name} id={u.userId} size={28} />
                <div className="min-w-0">
                  <div className="flex items-center gap-1.5 truncate text-sm font-medium">{u.name}{idle.has(u.userId) && u.status !== "offboarded" && <Badge tone="amber">{t("không hoạt động {n} ngày", { n: idle.get(u.userId) ?? 0 })}</Badge>}</div>
                  <div className="truncate text-xs text-fg-muted">{u.email}</div>
                </div>
              </div>
              <span className="text-xs text-fg-muted"><RelTime at={u.createdAt} /></span>
              <span className="text-xs text-fg-muted">{u.lastSeenAt ? <RelTime at={u.lastSeenAt} /> : t("chưa đăng nhập")}</span>
              <span className="text-right text-sm tabular-nums text-fg-muted">{u.workspaces}</span>
              <span className="flex justify-end gap-1">
                {u.status === "pending" ? <PendingActions userId={u.userId} /> : u.status === "offboarded" ? <Badge>{t("đã nghỉ")}</Badge> : u.disabledAt ? <Badge tone="rose">{t("đã khoá")}</Badge> : u.isInstanceAdmin ? <Badge tone="violet">{t("quản trị")}</Badge>
                  : u.adminDashboard ? <Badge tone="sky">Admin Dashboard</Badge> : <Badge>{t("Chỉ Chat")}</Badge>}
              </span>
            </button>
          ))}
        </div>
      </Card>
      <OrphanedWork />
      {open === "new" && <CreateSheet onClose={() => setOpen(null)} onCreated={(id) => setOpen(id)} />}
      {open && open !== "new" && <UserSheet userId={open} self={open === me.userId} onClose={() => setOpen(null)} />}
    </>
  );
}

function CreateSheet({ onClose, onCreated }: { onClose: () => void; onCreated: (id: string) => void }) {
  const queries = useQueryClient();
  const [f, setF] = useState({ email: "", name: "", initialPassword: "", isInstanceAdmin: false, adminDashboard: true });
  const create = useMutation({
    mutationFn: () => api.identity.createUser(f),
    onSuccess: (r) => { void queries.invalidateQueries({ queryKey: ["users"] }); onCreated(r.userId); },
  });
  const valid = f.email.includes("@") && f.name.trim().length > 0 && f.initialPassword.length >= 10;
  return (
    <Sheet title={t("Thêm người dùng")} onClose={onClose}
      footer={<><button className="btn-ghost" onClick={onClose}>{t("Huỷ")}</button><button className="btn-primary" disabled={!valid || create.isPending} onClick={() => create.mutate()}>{t("Tạo người dùng")}</button></>}>
      <div className="space-y-3">
        <ErrorBox error={create.error ? errorMessage(create.error) : null} />
        <Field label="Email"><input className="input" type="email" value={f.email} onChange={(e) => setF({ ...f, email: e.target.value })} autoFocus /></Field>
        <Field label={t("Tên")}><input className="input" value={f.name} onChange={(e) => setF({ ...f, name: e.target.value })} /></Field>
        <Field label={t("Mật khẩu ban đầu (≥ 10 ký tự)")}><input className="input" type="password" autoComplete="new-password" value={f.initialPassword} onChange={(e) => setF({ ...f, initialPassword: e.target.value })} /></Field>
        <Access value={f} onChange={(v) => setF({ ...f, ...v })} />
        <p className="text-xs text-fg-subtle">{t("Thêm vào workspace ở trang Workspace hoặc Thành viên sau khi tạo.")}</p>
      </div>
    </Sheet>
  );
}

function Access({ value, onChange, lockAdmin }: { value: { isInstanceAdmin: boolean; adminDashboard: boolean }; onChange: (v: { isInstanceAdmin: boolean; adminDashboard: boolean }) => void; lockAdmin?: boolean }) {
  return (
    <fieldset className="space-y-2 rounded-xl border border-line p-3">
      <legend className="px-1 text-xs text-fg-muted">{t("Quyền")}</legend>
      <label className="flex items-start gap-2 text-sm">
        <input type="checkbox" className="mt-0.5" checked={value.adminDashboard || value.isInstanceAdmin} disabled={value.isInstanceAdmin}
          onChange={(e) => onChange({ ...value, adminDashboard: e.target.checked })} />
        <span>{t("Vào Admin Dashboard")}<span className="block text-xs text-fg-muted">{t("Tắt: chỉ dùng Chat (mặc định cho người tự đăng ký).")}</span></span>
      </label>
      <label className="flex items-start gap-2 text-sm">
        <input type="checkbox" className="mt-0.5" checked={value.isInstanceAdmin} disabled={lockAdmin} onChange={(e) => onChange({ ...value, isInstanceAdmin: e.target.checked })} />
        <span>{t("Quản trị hệ thống")}<span className="block text-xs text-fg-muted">{t("Quản lý mọi người dùng và workspace.")}</span></span>
      </label>
    </fieldset>
  );
}

function UserSheet({ userId, self, onClose }: { userId: string; self: boolean; onClose: () => void }) {
  const queries = useQueryClient();
  const detail = useQuery({ queryKey: ["user", userId], queryFn: () => api.identity.getUser({ userId }) });
  const u = detail.data?.user;
  const [edit, setEdit] = useState<{ name: string; email: string; isInstanceAdmin: boolean; adminDashboard: boolean } | null>(null);
  const [password, setPassword] = useState("");
  const [confirm, setConfirm] = useState<"delete" | "disable" | "offboard" | null>(null);
  const done = () => { void queries.invalidateQueries({ queryKey: ["users"] }); void queries.invalidateQueries({ queryKey: ["user", userId] }); };
  const save = useMutation({ mutationFn: () => api.identity.updateUser({ userId, ...edit! }), onSuccess: () => { setEdit(null); done(); } });
  const reset = useMutation({ mutationFn: () => api.identity.resetUserPassword({ userId, password }), onSuccess: () => setPassword("") });
  const disable = useMutation({ mutationFn: (disabled: boolean) => api.identity.setUserDisabled({ userId, disabled }), onSuccess: () => { setConfirm(null); done(); } });
  const remove = useMutation({ mutationFn: () => api.identity.deleteUser({ userId }), onSuccess: () => { done(); onClose(); } });
  const integrations = useMutation({ mutationFn: (value: boolean) => api.identity.setIntegrationsAdmin({ userId, value }), onSuccess: done });
  const err = [detail.error, save.error, reset.error, disable.error, remove.error, integrations.error].find(Boolean);
  const form = edit ?? (u ? { name: u.name, email: u.email, isInstanceAdmin: u.isInstanceAdmin, adminDashboard: u.adminDashboard } : null);
  return (
    <Sheet title={u?.name ?? t("Đang tải…")} subtitle={u?.email} onClose={onClose} wide
      footer={u && <>
        {!self && <button className="btn-ghost text-danger" onClick={() => setConfirm("delete")}><Trash2 size={14} /> {t("Xoá")}</button>}
        {!self && u.status !== "offboarded" && <button className="btn-ghost" onClick={() => setConfirm("offboard")}><LogOut size={14} /> {t("Đánh dấu đã nghỉ")}</button>}
        {!self && u.status !== "offboarded" && (u.disabledAt
          ? <button className="btn-ghost" onClick={() => disable.mutate(false)}><Unlock size={14} /> {t("Mở khoá")}</button>
          : <button className="btn-ghost" onClick={() => setConfirm("disable")}><Lock size={14} /> {t("Khoá tài khoản")}</button>)}
        <span className="flex-1" />
        <button className="btn-primary" disabled={!edit || save.isPending} onClick={() => save.mutate()}>{t("Lưu thay đổi")}</button>
      </>}>
      {!u || !form ? <Skeleton rows={6} /> : (
        <div className="space-y-5">
          <ErrorBox error={err ? errorMessage(err) : null} />
          <div className="flex items-center gap-3">
            <Avatar name={u.name} id={u.userId} size={44} />
            <div className="grid flex-1 grid-cols-3 gap-2 text-xs">
              <Info label={t("Ngày đăng ký")}><RelTime at={u.createdAt} /></Info>
              <Info label={t("Hoạt động")}>{u.lastSeenAt ? <RelTime at={u.lastSeenAt} /> : t("chưa đăng nhập")}</Info>
              <Info label={t("Trạng thái")}>{u.disabledAt ? <span className="text-danger">{t("đã khoá")}</span> : <span className="text-success">{t("đang hoạt động")}</span>}</Info>
            </div>
          </div>
          <section className="space-y-3">
            <h3 className="text-sm font-semibold">{t("Thông tin")}</h3>
            <Field label={t("Tên")}><input className="input" value={form.name} onChange={(e) => setEdit({ ...form, name: e.target.value })} /></Field>
            <Field label="Email"><input className="input" type="email" value={form.email} onChange={(e) => setEdit({ ...form, email: e.target.value })} /></Field>
            <Access value={form} lockAdmin={self} onChange={(v) => setEdit({ ...form, ...v })} />
            <label className="flex items-center gap-2 text-sm">
              <input type="checkbox" checked={u.integrationsAdmin || u.isInstanceAdmin} disabled={u.isInstanceAdmin || integrations.isPending} onChange={(e) => integrations.mutate(e.target.checked)} />
              {t("Quản trị tích hợp")}
            </label>
          </section>
          <Memberships email={u.email} userId={u.userId} workspaces={detail.data!.workspaces} />
          <section className="space-y-2">
            <h3 className="flex items-center gap-2 text-sm font-semibold"><KeyRound size={14} /> {t("Đặt lại mật khẩu")}</h3>
            <div className="flex gap-2">
              <input className="input" type="password" autoComplete="new-password" placeholder={t("Mật khẩu mới (≥ 10 ký tự)")} value={password} onChange={(e) => setPassword(e.target.value)} />
              <button className="btn-ghost shrink-0" disabled={password.length < 10 || reset.isPending} onClick={() => reset.mutate()}>{t("Đặt lại")}</button>
            </div>
            {reset.isSuccess && <div className="text-xs text-success">{t("Đã đặt mật khẩu mới; mọi phiên đăng nhập của người này đã đăng xuất.")}</div>}
          </section>
        </div>
      )}
      {confirm === "disable" && u && (
        <ConfirmDialog title={t("Khoá {name}?", { name: u.name })} action={t("Khoá tài khoản")} busy={disable.isPending} onClose={() => setConfirm(null)} onConfirm={() => disable.mutate(true)}>
          {t("Người này bị đăng xuất khỏi mọi thiết bị, API key bị thu hồi. Dữ liệu (hội thoại, file) giữ nguyên; mở khoá được bất cứ lúc nào.")}
        </ConfirmDialog>
      )}
      {confirm === "offboard" && u && <OffboardSheet user={u} onClose={() => setConfirm(null)} onDone={() => { setConfirm(null); done(); }} />}
      {confirm === "delete" && u && (
        <ConfirmDialog title={t("Xoá {name}?", { name: u.name })} action={t("Xoá vĩnh viễn")} confirmText={u.email} busy={remove.isPending} onClose={() => setConfirm(null)} onConfirm={() => remove.mutate()}>
          {t("Xoá tài khoản, phiên đăng nhập, API key và tư cách thành viên. Không hoàn tác được. Người đã có hội thoại hoặc file thì không xoá được — hãy khoá.")}
        </ConfirmDialog>
      )}
    </Sheet>
  );
}

function Info({ label, children }: { label: string; children: React.ReactNode }) {
  return <div className="rounded-lg bg-surface-2 px-2.5 py-1.5"><div className="text-fg-subtle">{label}</div><div className="text-sm">{children}</div></div>;
}

function Memberships({ email, userId, workspaces }: { email: string; userId: string; workspaces: Membership[] }) {
  const queries = useQueryClient();
  const roles = (useRoles().data?.roles ?? []).map((r) => r.name);
  const all = useQuery({ queryKey: ["workspaces-admin"], queryFn: () => api.identity.listWorkspaces({}) });
  const [add, setAdd] = useState({ workspaceId: "", role: "member" });
  const done = () => { void queries.invalidateQueries({ queryKey: ["user", userId] }); void queries.invalidateQueries({ queryKey: ["users"] }); void queries.invalidateQueries({ queryKey: ["workspaces-admin"] }); };
  const set = useMutation({ mutationFn: (x: { workspaceId: string; role: string }) => api.identity.setMemberRole({ ...x, email }), onSuccess: () => { setAdd({ workspaceId: "", role: "member" }); done(); } });
  const drop = useMutation({ mutationFn: (workspaceId: string) => api.identity.removeMember({ workspaceId, userId }), onSuccess: done });
  const others = (all.data?.workspaces ?? []).filter((w) => !workspaces.some((m) => m.workspaceId === w.workspaceId));
  const err = set.error ?? drop.error;
  return (
    <section className="space-y-2">
      <h3 className="text-sm font-semibold">{t("Workspace ({n})", { n: workspaces.length })}</h3>
      <ErrorBox error={err ? errorMessage(err) : null} />
      {workspaces.length === 0 ? <div className="text-sm text-fg-subtle">{t("Chưa thuộc workspace nào.")}</div> : (
        <ul className="divide-y divide-line rounded-xl border border-line">
          {workspaces.map((w) => (
            <li key={w.workspaceId} className="flex items-center gap-2 px-3 py-2 text-sm">
              <span className="min-w-0 flex-1 truncate">{w.name} <span className="mono text-xs text-fg-subtle">{w.slug}</span></span>
              <select className="input w-32" value={w.role} onChange={(e) => set.mutate({ workspaceId: w.workspaceId, role: e.target.value })}>{roles.map((r) => <option key={r}>{r}</option>)}</select>
              <button className="rounded-lg p-1.5 text-fg-muted hover:bg-surface-2 hover:text-danger" aria-label={t("Gỡ khỏi workspace")} onClick={() => drop.mutate(w.workspaceId)}><UserMinus size={15} /></button>
            </li>
          ))}
        </ul>
      )}
      {others.length > 0 && (
        <div className="flex gap-2">
          <select className="input" value={add.workspaceId} onChange={(e) => setAdd({ ...add, workspaceId: e.target.value })}>
            <option value="">{t("Thêm vào workspace…")}</option>{others.map((w) => <option key={w.workspaceId} value={w.workspaceId}>{w.name} ({w.slug})</option>)}
          </select>
          <select className="input w-32" value={add.role} onChange={(e) => setAdd({ ...add, role: e.target.value })}>{roles.map((r) => <option key={r}>{r}</option>)}</select>
          <button className="btn-ghost shrink-0" disabled={!add.workspaceId || set.isPending} onClick={() => set.mutate(add)}><Plus size={14} /> {t("Thêm")}</button>
        </div>
      )}
    </section>
  );
}

function PendingActions({ userId }: { userId: string }) {
  const queries = useQueryClient();
  const done = () => void queries.invalidateQueries({ queryKey: ["users"] });
  const approve = useMutation({ mutationFn: () => api.identity.approveUser({ userId }), onSuccess: done });
  const reject = useMutation({ mutationFn: () => api.identity.rejectUser({ userId }), onSuccess: done });
  const busy = approve.isPending || reject.isPending;
  const error = approve.error ?? reject.error;
  return (
    <span className="flex items-center gap-1" onClick={(e) => e.stopPropagation()} title={error ? errorMessage(error) : undefined}>
      <span role="button" tabIndex={0} aria-disabled={busy} className="btn-primary px-2 py-0.5 text-xs" onClick={() => !busy && approve.mutate()}><Check size={12} />{t("Duyệt")}</span>
      <span role="button" tabIndex={0} aria-disabled={busy} className="btn-ghost px-2 py-0.5 text-xs text-danger" onClick={() => !busy && reject.mutate()}><X size={12} />{t("Từ chối")}</span>
    </span>
  );
}

function OffboardSheet({ user, onClose, onDone }: { user: UserSummary; onClose: () => void; onDone: () => void }) {
  const owned = useQuery({ queryKey: ["owned-projects", user.userId], queryFn: () => api.identity.listOwnedProjects({ userId: user.userId }) });
  const users = useQuery({ queryKey: ["users"], queryFn: () => api.identity.listUsers({}) });
  const [perProject, setPerProject] = useState<Record<string, string>>({});
  const [fallback, setFallback] = useState("");
  const projects = owned.data?.projects ?? [];
  const people = (users.data?.users ?? []).filter((x) => x.userId !== user.userId && (x.status || "active") === "active" && !x.disabledAt);
  const ready = owned.isSuccess && projects.every((p) => !!perProject[p.projectId]);
  const offboard = useMutation({
    mutationFn: () => api.identity.offboardUser({
      userId: user.userId, defaultToUserId: fallback,
      perProject: projects.map((p) => ({ projectId: p.projectId, toUserId: perProject[p.projectId] })),
    }),
    onSuccess: onDone,
  });
  const pick = (value: string, onChange: (v: string) => void, label: string) => (
    <select className="input" value={value} onChange={(e) => onChange(e.target.value)} aria-label={label}>
      <option value="">{t("Chọn người nhận")}</option>
      {people.map((x) => <option key={x.userId} value={x.userId}>{x.name} · {x.email}</option>)}
    </select>
  );
  return (
    <Sheet title={t("Đánh dấu đã nghỉ: {name}", { name: user.name })} onClose={onClose}
      footer={<><button className="btn-ghost" onClick={onClose}>{t("Huỷ")}</button><button className="btn-danger" disabled={!ready || offboard.isPending} onClick={() => offboard.mutate()}>{t("Đánh dấu đã nghỉ")}</button></>}>
      <div className="space-y-4">
        <ErrorBox error={owned.error ? errorMessage(owned.error) : offboard.error ? errorMessage(offboard.error) : null} />
        <section className="space-y-2">
          <h3 className="text-sm font-semibold">{t("Chủ sở hữu mới cho từng project")}</h3>
          {owned.isLoading ? <Skeleton rows={2} /> : projects.length === 0 ? <div className="text-sm text-fg-subtle">{t("Người này không sở hữu project nào.")}</div> : projects.map((p) => (
            <div key={p.projectId} className="grid grid-cols-[minmax(0,6rem)_minmax(0,1fr)] items-center gap-2 text-sm">
              <span className="mono text-xs">{p.key}</span>
              {pick(perProject[p.projectId] ?? "", (v) => setPerProject({ ...perProject, [p.projectId]: v }), p.key)}
            </div>
          ))}
        </section>
        <Field label={t("Người nhận mặc định (task đang mở)")}>{pick(fallback, setFallback, t("Người nhận mặc định (task đang mở)"))}</Field>
      </div>
    </Sheet>
  );
}

function OrphanedWork() {
  const work = useQuery({ queryKey: ["orphaned-work"], queryFn: () => api.tasksAccess.listOrphanedWork({ projectIds: [] }) });
  const rows = work.data?.work ?? [];
  const kinds: Record<string, string> = { item: t("Task đang mở"), invite: t("Lời mời còn hạn"), owner: t("Chủ sở hữu đã nghỉ") };
  if (!work.isLoading && rows.length === 0 && !work.error) return null;
  return (
    <Card title={t("Việc treo")} className="mt-4">
      <ErrorBox error={work.error ? errorMessage(work.error) : null} />
      {work.isLoading ? <Skeleton rows={2} /> : (
        <div className="divide-y divide-line">
          {rows.map((w) => (
            <div key={`${w.kind}-${w.refId}`} className="flex flex-wrap items-center gap-2 py-1.5 text-sm">
              <span className="mono w-20 text-xs text-fg-subtle">{w.projectKey}</span>
              <Badge>{kinds[w.kind] ?? w.kind}</Badge>
              <span className="min-w-0 flex-1 truncate">{w.title}</span>
              <span className="text-xs text-fg-muted">{w.userName}</span>
            </div>
          ))}
        </div>
      )}
    </Card>
  );
}
