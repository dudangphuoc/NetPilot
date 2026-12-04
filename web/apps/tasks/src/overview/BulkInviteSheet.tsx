import { useState } from "react";
import { useMutation } from "@tanstack/react-query";
import { Plus, X } from "lucide-react";
import { api, errorMessage, type BulkInviteResponse } from "@copilot/client";
import { ErrorBox, Field, isEmail, isPersonName, Sheet, t } from "@copilot/ui";
import { roleLabel } from "../ProjectList";

type Row = { name: string; email: string };
type ProjectOption = { id: string; key: string; name: string };

export const assignableRoles = ["admin", "write", "read"] as const;

export function BulkInviteSheet({ projects, initial, onClose, onDone }: { projects: ProjectOption[]; initial: string[]; onClose: () => void; onDone: (r: BulkInviteResponse) => void }) {
  const [rows, setRows] = useState<Row[]>([{ name: "", email: "" }]);
  const [role, setRole] = useState("write");
  const [chosen, setChosen] = useState<Set<string>>(() => new Set(initial));
  const valid = rows.every((r) => isPersonName(r.name) && isEmail(r.email));
  const invite = useMutation({
    mutationFn: () => api.tasksPortfolio.bulkInvite({ invitees: rows.map((r) => ({ name: r.name.trim(), email: r.email.trim() })), projectIds: [...chosen], role }),
    onSuccess: (r) => { onDone(r); onClose(); },
  });
  const set = (i: number, patch: Partial<Row>) => setRows(rows.map((r, j) => (j === i ? { ...r, ...patch } : r)));
  const toggle = (id: string) => { const next = new Set(chosen); if (next.has(id)) next.delete(id); else next.add(id); setChosen(next); };
  const footer = <>
    <button className="btn-ghost" onClick={onClose}>{t("Huỷ")}</button>
    <button className="btn-primary" disabled={!valid || chosen.size === 0 || invite.isPending} onClick={() => invite.mutate()}>{t("Mời")}</button>
  </>;
  return (
    <Sheet title={t("Mời hàng loạt")} onClose={onClose} wide footer={footer}>
      <div className="flex flex-col gap-4 text-sm">
        <ErrorBox error={invite.error ? errorMessage(invite.error) : null} />
        <div className="flex flex-col gap-2">
          {rows.map((r, i) => (
            <div key={i} className="grid grid-cols-[minmax(0,1fr)_minmax(0,1fr)_2rem] items-start gap-2">
              <div>
                <input className="input" placeholder={t("Tên")} aria-label={t("Tên")} value={r.name} maxLength={80} onChange={(e) => set(i, { name: e.target.value })} />
                {r.name !== "" && !isPersonName(r.name) && <div className="mt-1 text-xs text-danger">{t("Tên 1–80 ký tự.")}</div>}
              </div>
              <div>
                <input className="input" type="email" placeholder="Email" aria-label="Email" value={r.email} onChange={(e) => set(i, { email: e.target.value })} />
                {r.email !== "" && !isEmail(r.email) && <div className="mt-1 text-xs text-danger">{t("Email không hợp lệ.")}</div>}
              </div>
              <button type="button" className="btn-ghost h-8 w-8 px-0" aria-label={t("Xoá")} title={t("Xoá")} disabled={rows.length === 1}
                onClick={() => setRows(rows.filter((_, j) => j !== i))}><X size={14} /></button>
            </div>
          ))}
          <div><button type="button" className="btn-ghost" onClick={() => setRows([...rows, { name: "", email: "" }])}><Plus size={14} />{t("Thêm dòng")}</button></div>
        </div>
        <Field label={t("Vai trò")}>
          <select className="input" value={role} onChange={(e) => setRole(e.target.value)}>
            {assignableRoles.map((r) => <option key={r} value={r}>{roleLabel(r)}</option>)}
          </select>
        </Field>
        <Field label={t("Project")}>
          <div className="grid grid-cols-[repeat(auto-fill,minmax(12rem,1fr))] gap-2">
            {projects.map((p) => (
              <label key={p.id} className="flex items-center gap-2"><input type="checkbox" checked={chosen.has(p.id)} onChange={() => toggle(p.id)} />
                <span className="mono text-xs text-fg-subtle">{p.key}</span><span className="truncate">{p.name}</span></label>
            ))}
          </div>
        </Field>
      </div>
    </Sheet>
  );
}
