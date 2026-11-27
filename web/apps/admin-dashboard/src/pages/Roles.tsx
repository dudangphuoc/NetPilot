import { useState } from "react";
import { useMutation, useQueryClient } from "@tanstack/react-query";
import { Plus, Trash2 } from "lucide-react";
import { api, errorMessage } from "@copilot/client";
import { Badge, Card, ConfirmDialog, ErrorBox, Field, PageHeader, Sheet, Skeleton, t } from "@copilot/ui";
import { permissionLabel, useRoles } from "./roleLabels";

/** C-42: the role → permission matrix of the instance. Owner always has everything; instance admins tick what the
 * other roles grant and add roles of their own (starting from an existing one). */
export function Roles() {
  const queries = useQueryClient();
  const matrix = useRoles();
  const [adding, setAdding] = useState(false);
  const [removing, setRemoving] = useState<string | null>(null);
  const done = () => { void queries.invalidateQueries({ queryKey: ["role-matrix"] }); void queries.invalidateQueries({ queryKey: ["me"] }); };
  const toggle = useMutation({ mutationFn: (x: { role: string; permission: string; granted: boolean }) => api.identity.setRolePermission(x), onSettled: done });
  const remove = useMutation({ mutationFn: (name: string) => api.identity.deleteRole({ name }), onSuccess: () => { setRemoving(null); done(); } });
  const roles = matrix.data?.roles ?? [];
  const catalog = matrix.data?.catalog ?? [];
  return (
    <>
      <PageHeader title={t("Vai trò & quyền")} actions={<button className="btn-primary" onClick={() => setAdding(true)}><Plus size={14} /> {t("Thêm vai trò")}</button>}>
        {t("Áp dụng cho mọi workspace. Ai cũng luôn thấy dữ liệu của chính mình; các quyền dưới đây mở rộng phạm vi thấy và sửa.")}
      </PageHeader>
      <ErrorBox error={[matrix.error, toggle.error, remove.error].find(Boolean) ? errorMessage([matrix.error, toggle.error, remove.error].find(Boolean)) : null} />
      <Card className="!p-0 overflow-x-auto">
        {matrix.isLoading ? <div className="p-4"><Skeleton rows={8} /></div> : (
          <table className="w-full min-w-max text-sm">
            <thead>
              <tr className="border-b border-line text-left">
                <th className="px-4 py-3 text-[11px] font-medium uppercase tracking-wide text-fg-subtle">{t("Quyền")}</th>
                {roles.map((r) => (
                  <th key={r.name} className="px-3 py-3 text-center">
                    <div className="font-medium">{r.label}</div>
                    <div className="flex items-center justify-center gap-1 text-[11px] text-fg-subtle">
                      <span className="mono">{r.name}</span>
                      {!r.builtin && <button className="rounded p-0.5 hover:text-danger" aria-label={t("Xoá vai trò")} onClick={() => setRemoving(r.name)}><Trash2 size={12} /></button>}
                    </div>
                  </th>
                ))}
              </tr>
            </thead>
            <tbody>
              {catalog.map((p) => {
                const l = permissionLabel(p);
                return (
                  <tr key={p} className="border-t border-line/60 hover:bg-surface-2/50">
                    <td className="px-4 py-2.5"><div>{l.title}</div><div className="text-xs text-fg-muted">{l.text}</div><div className="mono text-[11px] text-fg-subtle">{p}</div></td>
                    {roles.map((r) => (
                      <td key={r.name} className="px-3 text-center">
                        <input type="checkbox" className="size-4 accent-[var(--t-primary)]" checked={r.permissions.includes(p)} disabled={r.name === "owner" || toggle.isPending}
                          aria-label={`${r.label}: ${l.title}`} onChange={(e) => toggle.mutate({ role: r.name, permission: p, granted: e.target.checked })} />
                      </td>
                    ))}
                  </tr>
                );
              })}
            </tbody>
          </table>
        )}
      </Card>
      <p className="mt-2 text-xs text-fg-subtle">{t("Owner luôn có mọi quyền. Thay đổi có hiệu lực trong khoảng 30 giây trên mọi node.")} <Badge>owner = *</Badge></p>
      {adding && <AddRole names={roles.map((r) => r.name)} onClose={() => setAdding(false)} onDone={done} />}
      {removing && (
        <ConfirmDialog title={t("Xoá vai trò {name}?", { name: removing })} action={t("Xoá vai trò")} busy={remove.isPending} onClose={() => setRemoving(null)} onConfirm={() => remove.mutate(removing)}>
          {t("Chỉ xoá được vai trò không ai đang giữ và không có mã mời còn hiệu lực.")}
        </ConfirmDialog>
      )}
    </>
  );
}

function AddRole({ names, onClose, onDone }: { names: string[]; onClose: () => void; onDone: () => void }) {
  const [f, setF] = useState({ name: "", label: "", copyFrom: "member" });
  const create = useMutation({ mutationFn: () => api.identity.createRole(f), onSuccess: () => { onDone(); onClose(); } });
  const valid = /^[a-z][a-z0-9-]{1,31}$/.test(f.name) && f.label.trim().length > 0;
  return (
    <Sheet title={t("Thêm vai trò")} onClose={onClose}
      footer={<><button className="btn-ghost" onClick={onClose}>{t("Huỷ")}</button><button className="btn-primary" disabled={!valid || create.isPending} onClick={() => create.mutate()}>{t("Thêm vai trò")}</button></>}>
      <div className="space-y-3">
        <ErrorBox error={create.error ? errorMessage(create.error) : null} />
        <Field label={t("Tên hiển thị")}><input className="input" value={f.label} onChange={(e) => setF({ ...f, label: e.target.value })} autoFocus /></Field>
        <Field label={t("Mã (chữ thường, số, -)")}><input className="input mono" value={f.name} onChange={(e) => setF({ ...f, name: e.target.value.toLowerCase() })} placeholder="analyst" /></Field>
        <Field label={t("Bắt đầu từ quyền của")}>
          <select className="input" value={f.copyFrom} onChange={(e) => setF({ ...f, copyFrom: e.target.value })}>
            <option value="">{t("Không quyền nào")}</option>{names.map((n) => <option key={n}>{n}</option>)}
          </select>
        </Field>
      </div>
    </Sheet>
  );
}
