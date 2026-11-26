import { useState } from "react";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { api, errorMessage } from "@copilot/client";
import { Card, ErrorBox, Field, OnceSecret, PageHeader, RelTime, t } from "@copilot/ui";
import { useSession, useWorkspaceId } from "@copilot/ui";

const roles = ["owner", "admin", "builder", "approver", "viewer"];

/** S-11: members and roles, invite (create user), my API keys. */
export function Members() {
  const ws = useWorkspaceId();
  const { me } = useSession();
  const queries = useQueryClient();
  const members = useQuery({ queryKey: ["members", ws], queryFn: () => api.identity.listMembers({ workspaceId: ws }) });
  const keys = useQuery({ queryKey: ["apikeys"], queryFn: () => api.identity.listApiKeys({}) });
  const [invite, setInvite] = useState({ email: "", name: "", role: "viewer", password: "" });
  const [newKey, setNewKey] = useState("");
  const [keyName, setKeyName] = useState("");
  const setRole = useMutation({ mutationFn: ({ email, role }: { email: string; role: string }) => api.identity.setMemberRole({ workspaceId: ws, email, role }), onSettled: () => queries.invalidateQueries({ queryKey: ["members"] }) });
  const add = useMutation({
    mutationFn: async () => {
      if (me.isInstanceAdmin) await api.identity.createUser({ email: invite.email, name: invite.name || invite.email, initialPassword: invite.password }).catch(() => undefined);
      await api.identity.setMemberRole({ workspaceId: ws, email: invite.email, role: invite.role });
    },
    onSuccess: () => { setInvite({ email: "", name: "", role: "viewer", password: "" }); queries.invalidateQueries({ queryKey: ["members"] }); },
  });
  const createKey = useMutation({ mutationFn: () => api.identity.createApiKey({ name: keyName, keyWorkspaceId: ws }), onSuccess: (r) => { setNewKey(r.token); setKeyName(""); queries.invalidateQueries({ queryKey: ["apikeys"] }); } });
  const revoke = useMutation({ mutationFn: (id: string) => api.identity.revokeApiKey({ keyId: id }), onSettled: () => queries.invalidateQueries({ queryKey: ["apikeys"] }) });
  const err = [setRole, add, createKey, revoke].map((m) => m.error).find(Boolean) ?? members.error;
  return (
    <>
      <PageHeader title={t("Thành viên & key")} />
      <ErrorBox error={err ? errorMessage(err) : null} />
      <div className="grid gap-4 lg:min-h-0 lg:flex-1 lg:grid-rows-[minmax(0,1fr)] lg:grid-cols-2">
        <Card fill title={t("Thành viên")}>
          <table className="w-full text-sm"><tbody>
            {members.data?.members.map((m) => (
              <tr key={m.userId} className="border-t border-line">
                <td className="py-1.5">{m.name}<div className="text-xs text-fg-muted">{m.email}</div></td>
                <td className="text-right"><select className="input w-32" value={m.role} onChange={(e) => setRole.mutate({ email: m.email, role: e.target.value })}>{roles.map((r) => <option key={r}>{r}</option>)}</select></td>
              </tr>
            ))}
          </tbody></table>
          <div className="mt-3 grid grid-cols-2 gap-2">
            <Field label="Email"><input className="input" value={invite.email} onChange={(e) => setInvite({ ...invite, email: e.target.value })} /></Field>
            <Field label={t("Vai trò")}><select className="input" value={invite.role} onChange={(e) => setInvite({ ...invite, role: e.target.value })}>{roles.map((r) => <option key={r}>{r}</option>)}</select></Field>
            {me.isInstanceAdmin && <>
              <Field label={t("Tên (người mới)")}><input className="input" value={invite.name} onChange={(e) => setInvite({ ...invite, name: e.target.value })} /></Field>
              <Field label={t("Mật khẩu ban đầu (≥ 10 ký tự)")}><input className="input" type="password" autoComplete="new-password" value={invite.password} onChange={(e) => setInvite({ ...invite, password: e.target.value })} /></Field>
            </>}
          </div>
          <button className="btn-primary mt-2" disabled={!invite.email} onClick={() => add.mutate()}>{t("Thêm vào workspace")}</button>
        </Card>
        <Card fill title={t("API key của tôi")}>
          {newKey && <div className="mb-3"><OnceSecret value={newKey} onDone={() => setNewKey("")} /></div>}
          <table className="w-full text-sm"><tbody>
            {keys.data?.keys.map((k) => (
              <tr key={k.keyId} className="border-t border-line">
                <td className="py-1.5">{k.name}<div className="mono text-xs text-fg-muted">{k.hint}</div></td>
                <td className="text-xs text-fg-muted">{t("dùng")} <RelTime at={k.lastUsedAt} /></td>
                <td className="text-right">{k.revokedAt ? <span className="text-xs text-fg-subtle">{t("đã thu hồi")}</span> : <button className="btn-ghost px-2 py-0.5 text-xs" onClick={() => revoke.mutate(k.keyId)}>{t("Thu hồi")}</button>}</td>
              </tr>
            ))}
          </tbody></table>
          <div className="mt-3 flex gap-2">
            <input className="input" placeholder={t("tên key (vd. ci)")} value={keyName} onChange={(e) => setKeyName(e.target.value)} />
            <button className="btn-primary" disabled={!keyName} onClick={() => createKey.mutate()}>{t("Tạo key (giới hạn workspace này)")}</button>
          </div>
        </Card>
      </div>
    </>
  );
}
