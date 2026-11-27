import { useState } from "react";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { Copy, Link2, Plus, Trash2, UserMinus } from "lucide-react";
import { api, errorMessage } from "@copilot/client";
import { Avatar, Badge, Card, ConfirmDialog, ErrorBox, Field, locale, OnceSecret, PageHeader, RelTime, Sheet, t, useSession, useWorkspaceId } from "@copilot/ui";
import { useRoles } from "./roleLabels";

/** S-11 / C-42: members of the current workspace and their roles (from the role matrix), invite links that make people
 * join this workspace (sign-up or signed in), and my API keys. */
export function Members() {
  const ws = useWorkspaceId();
  const { me, workspace } = useSession();
  const queries = useQueryClient();
  const roles = useRoles();
  const roleNames = (roles.data?.roles ?? []).map((r) => r.name);
  const members = useQuery({ queryKey: ["members", ws], queryFn: () => api.identity.listMembers({ workspaceId: ws }) });
  const invites = useQuery({ queryKey: ["invites", ws], queryFn: () => api.identity.listInvites({ workspaceId: ws }) });
  const keys = useQuery({ queryKey: ["apikeys"], queryFn: () => api.identity.listApiKeys({}) });
  const [add, setAdd] = useState({ email: "", role: "member" });
  const [invite, setInvite] = useState(false);
  const [remove, setRemove] = useState<{ userId: string; name: string } | null>(null);
  const [newKey, setNewKey] = useState("");
  const [keyName, setKeyName] = useState("");
  const refresh = () => { void queries.invalidateQueries({ queryKey: ["members"] }); void queries.invalidateQueries({ queryKey: ["invites"] }); };
  const setRole = useMutation({ mutationFn: (x: { email: string; role: string }) => api.identity.setMemberRole({ workspaceId: ws, ...x }), onSuccess: () => { setAdd({ email: "", role: "member" }); refresh(); } });
  const drop = useMutation({ mutationFn: (userId: string) => api.identity.removeMember({ workspaceId: ws, userId }), onSuccess: () => { setRemove(null); refresh(); } });
  const revokeInvite = useMutation({ mutationFn: (code: string) => api.identity.revokeInvite({ workspaceId: ws, code }), onSettled: refresh });
  const createKey = useMutation({ mutationFn: () => api.identity.createApiKey({ name: keyName, keyWorkspaceId: ws }), onSuccess: (r) => { setNewKey(r.token); setKeyName(""); void queries.invalidateQueries({ queryKey: ["apikeys"] }); } });
  const revokeKey = useMutation({ mutationFn: (id: string) => api.identity.revokeApiKey({ keyId: id }), onSettled: () => queries.invalidateQueries({ queryKey: ["apikeys"] }) });
  const err = [setRole.error, drop.error, revokeInvite.error, createKey.error, revokeKey.error, members.error, invites.error].find(Boolean);
  const link = (code: string) => `${location.origin.replace("admin.", "")}/chat/?invite=${code}`;
  const open = (invites.data?.invites ?? []).filter((i) => !i.revokedAt);
  return (
    <>
      <PageHeader title={t("Thành viên & key")}>{t("Thành viên của workspace {name}. Một người có thể thuộc nhiều workspace với vai trò khác nhau.", { name: workspace?.name ?? "" })}</PageHeader>
      <ErrorBox error={err ? errorMessage(err) : null} />
      <div className="grid items-start gap-4 xl:grid-cols-[minmax(0,1.4fr)_minmax(0,1fr)]">
        <div className="space-y-4">
          <Card title={t("Thành viên ({n})", { n: members.data?.members.length ?? 0 })}>
            <div className="divide-y divide-line">
              {(members.data?.members ?? []).map((m) => (
                <div key={m.userId} className="flex items-center gap-3 py-2">
                  <Avatar name={m.name} id={m.userId} size={28} />
                  <span className="min-w-0 flex-1"><span className="block truncate text-sm">{m.name} {m.userId === me.userId && <Badge>{t("bạn")}</Badge>}</span><span className="block truncate text-xs text-fg-muted">{m.email}</span></span>
                  <select className="input w-36" value={m.role} onChange={(e) => setRole.mutate({ email: m.email, role: e.target.value })}>{roleNames.map((r) => <option key={r}>{r}</option>)}</select>
                  <button className="rounded-lg p-1.5 text-fg-muted hover:bg-surface-2 hover:text-danger" aria-label={t("Gỡ khỏi workspace")} onClick={() => setRemove({ userId: m.userId, name: m.name })}><UserMinus size={15} /></button>
                </div>
              ))}
            </div>
            <div className="mt-3 flex gap-2 border-t border-line pt-3">
              <input className="input" type="email" placeholder={t("Email người dùng đã có")} value={add.email} onChange={(e) => setAdd({ ...add, email: e.target.value })} />
              <select className="input w-36" value={add.role} onChange={(e) => setAdd({ ...add, role: e.target.value })}>{roleNames.map((r) => <option key={r}>{r}</option>)}</select>
              <button className="btn-primary shrink-0" disabled={!add.email.includes("@") || setRole.isPending} onClick={() => setRole.mutate(add)}><Plus size={14} /> {t("Thêm")}</button>
            </div>
          </Card>
          <Card title={t("Mã mời ({n})", { n: open.length })} actions={<button className="btn-primary" onClick={() => setInvite(true)}><Link2 size={14} /> {t("Tạo link mời")}</button>}>
            <p className="mb-2 text-xs text-fg-muted">{t("Người mở link đăng ký (hoặc đã đăng nhập) sẽ vào workspace này với vai trò của mã, thay vì tạo workspace cá nhân.")}</p>
            {open.length === 0 ? <div className="py-4 text-center text-sm text-fg-subtle">{t("Chưa có mã mời.")}</div> : (
              <div className="divide-y divide-line">
                {open.map((i) => (
                  <div key={i.code} className="flex items-center gap-3 py-2 text-sm">
                    <span className="mono font-medium">{i.code}</span><Badge>{i.role}</Badge>
                    <span className="flex-1 text-xs text-fg-muted">{t("{n} lần dùng", { n: i.uses })}{i.maxUses ? ` / ${i.maxUses}` : ""}{i.expiresAt && <> · {t("hết hạn {date}", { date: new Date(Number(i.expiresAt.seconds) * 1000).toLocaleDateString(locale()) })}</>}</span>
                    <button className="btn-ghost px-2 py-0.5 text-xs" onClick={() => void navigator.clipboard.writeText(link(i.code))}><Copy size={12} /> {t("Chép link")}</button>
                    <button className="rounded-lg p-1.5 text-fg-muted hover:text-danger" aria-label={t("Thu hồi")} onClick={() => revokeInvite.mutate(i.code)}><Trash2 size={14} /></button>
                  </div>
                ))}
              </div>
            )}
          </Card>
        </div>
        <Card title={t("API key của tôi")}>
          {newKey && <div className="mb-3"><OnceSecret value={newKey} onDone={() => setNewKey("")} /></div>}
          <div className="divide-y divide-line">
            {keys.data?.keys.map((k) => (
              <div key={k.keyId} className="flex items-center gap-2 py-2 text-sm">
                <span className="min-w-0 flex-1"><span className="block truncate">{k.name}</span><span className="mono text-xs text-fg-muted">{k.hint}</span></span>
                <span className="text-xs text-fg-muted">{t("dùng")} <RelTime at={k.lastUsedAt} /></span>
                {k.revokedAt ? <span className="text-xs text-fg-subtle">{t("đã thu hồi")}</span> : <button className="btn-ghost px-2 py-0.5 text-xs" onClick={() => revokeKey.mutate(k.keyId)}>{t("Thu hồi")}</button>}
              </div>
            ))}
          </div>
          <div className="mt-3 flex gap-2">
            <input className="input" placeholder={t("tên key (vd. ci)")} value={keyName} onChange={(e) => setKeyName(e.target.value)} />
            <button className="btn-primary shrink-0" disabled={!keyName} onClick={() => createKey.mutate()}>{t("Tạo key")}</button>
          </div>
        </Card>
      </div>
      {invite && <InviteSheet roles={roleNames} onClose={() => setInvite(false)} link={link} onDone={refresh} />}
      {remove && (
        <ConfirmDialog title={t("Gỡ {name} khỏi workspace?", { name: remove.name })} action={t("Gỡ khỏi workspace")} busy={drop.isPending} onClose={() => setRemove(null)} onConfirm={() => drop.mutate(remove.userId)}>
          {t("Người này mất quyền vào workspace; tài khoản và dữ liệu đã tạo vẫn giữ.")}
        </ConfirmDialog>
      )}
    </>
  );
}

function InviteSheet({ roles, link, onClose, onDone }: { roles: string[]; link: (code: string) => string; onClose: () => void; onDone: () => void }) {
  const ws = useWorkspaceId();
  const [f, setF] = useState({ role: "member", days: 7, maxUses: 0, email: "" });
  const config = useQuery({ queryKey: ["auth-config"], queryFn: () => api.auth.getAuthConfig({}) });
  const create = useMutation({ mutationFn: () => api.identity.createInvite({ workspaceId: ws, ...f, email: f.email.trim() }), onSuccess: onDone });
  const code = create.data?.code;
  return (
    <Sheet title={t("Tạo link mời")} onClose={onClose}
      footer={code ? <button className="btn-primary" onClick={onClose}>{t("Xong")}</button>
        : <><button className="btn-ghost" onClick={onClose}>{t("Huỷ")}</button><button className="btn-primary" disabled={create.isPending} onClick={() => create.mutate()}>{t("Tạo link mời")}</button></>}>
      <div className="space-y-3">
        <ErrorBox error={create.error ? errorMessage(create.error) : null} />
        {code ? (
          <div className="space-y-2">
            {f.email.trim() && <p className="rounded-lg bg-primary/10 px-3 py-2 text-sm">{t("Đã gửi lời mời qua email tới {email}.", { email: f.email.trim() })}</p>}
            <div className="text-sm">{t("Gửi link này cho người cần mời:")}</div>
            <div className="mono break-all rounded-lg bg-surface-2 p-3 text-sm">{link(code)}</div>
            <button className="btn-ghost" onClick={() => void navigator.clipboard.writeText(link(code))}><Copy size={14} /> {t("Chép link")}</button>
          </div>
        ) : <>
          {config.data?.mailEnabled && <Field label={t("Gửi qua email (không bắt buộc)")}><input className="input" type="email" placeholder="ten@congty.vn" value={f.email} onChange={(e) => setF({ ...f, email: e.target.value })} /></Field>}
          <Field label={t("Vai trò khi vào")}><select className="input" value={f.role} onChange={(e) => setF({ ...f, role: e.target.value })}>{roles.map((r) => <option key={r}>{r}</option>)}</select></Field>
          <Field label={t("Hết hạn sau (ngày, 0 = không hết hạn)")}><input className="input" type="number" min={0} max={365} value={f.days} onChange={(e) => setF({ ...f, days: Number(e.target.value) })} /></Field>
          <Field label={t("Số lần dùng tối đa (0 = không giới hạn)")}><input className="input" type="number" min={0} value={f.maxUses} onChange={(e) => setF({ ...f, maxUses: Number(e.target.value) })} /></Field>
        </>}
      </div>
    </Sheet>
  );
}
