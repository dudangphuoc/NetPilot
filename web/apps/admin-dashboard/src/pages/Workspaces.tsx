import { useState } from "react";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { ExternalLink, Globe, Plus, Trash2, UserMinus } from "lucide-react";
import { api, errorMessage, type WorkspaceSummary } from "@copilot/client";
import { useRoles } from "./roleLabels";
import { Badge, Card, ConfirmDialog, Empty, ErrorBox, Field, PageHeader, RelTime, Sheet, Skeleton, t, useSession } from "@copilot/ui";


/** C-40: every workspace with its address (<slug>.<domain>, "main" = the bare domain), owners and members; create,
 * rename / change slug, manage members and delete in the right-side sheet (instance admins). */
export function Workspaces() {
  const { me } = useSession();
  const [open, setOpen] = useState<string | "new" | null>(null);
  const list = useQuery({ queryKey: ["workspaces-admin"], queryFn: () => api.identity.listWorkspaces({}), enabled: me.isInstanceAdmin });
  if (!me.isInstanceAdmin) return <Empty>{t("Chỉ quản trị viên hệ thống quản lý workspace.")}</Empty>;
  const items = list.data?.workspaces ?? [];
  const base = list.data?.baseDomain ?? "";
  return (
    <>
      <PageHeader title="Workspace" actions={<button className="btn-primary" onClick={() => setOpen("new")}><Plus size={14} /> {t("Tạo workspace")}</button>}>
        {base ? t("Mỗi workspace có địa chỉ riêng {pattern}; {domain} mở workspace main.", { pattern: `<slug>.${base}`, domain: base })
          : t("Máy chủ này chưa bật địa chỉ theo workspace (Workspaces:BaseDomain).")}
      </PageHeader>
      <ErrorBox error={list.error ? errorMessage(list.error) : null} />
      <Card className="!p-0">
        <div className="grid grid-cols-[minmax(0,1fr)_minmax(0,1.2fr)_minmax(0,1fr)_80px_110px] gap-x-4 border-b border-line px-4 py-2 text-[11px] font-medium uppercase tracking-wide text-fg-subtle">
          <span>Workspace</span><span>{t("Địa chỉ")}</span><span>Owner</span><span className="text-right">{t("Thành viên")}</span><span className="text-right">{t("Tạo lúc")}</span>
        </div>
        <div className="p-1">
          {list.isLoading ? <div className="p-3"><Skeleton rows={4} /></div> : items.length === 0 ? <Empty>{t("Chưa có workspace.")}</Empty> : items.map((w) => (
            <button key={w.workspaceId} onClick={() => setOpen(w.workspaceId)}
              className="grid w-full grid-cols-[minmax(0,1fr)_minmax(0,1.2fr)_minmax(0,1fr)_80px_110px] items-center gap-x-4 rounded-lg px-3 py-2.5 text-left hover:bg-surface-2">
              <span className="min-w-0">
                <span className="block truncate text-sm font-medium">{w.name} {w.slug === "main" && <Badge tone="violet">{t("mặc định")}</Badge>}</span>
                <span className="mono block truncate text-xs text-fg-subtle">{w.slug}</span>
              </span>
              <span className="mono truncate text-xs text-fg-muted">{w.url ? w.url.replace("https://", "") : "—"}</span>
              <span className="truncate text-xs text-fg-muted">{w.owners || "—"}</span>
              <span className="text-right text-sm tabular-nums text-fg-muted">{w.members}</span>
              <span className="text-right text-xs text-fg-muted"><RelTime at={w.createdAt} /></span>
            </button>
          ))}
        </div>
      </Card>
      {open === "new" && <CreateSheet base={base} onClose={() => setOpen(null)} />}
      {open && open !== "new" && items.find((w) => w.workspaceId === open) && <WorkspaceSheet w={items.find((w) => w.workspaceId === open)!} onClose={() => setOpen(null)} />}
    </>
  );
}

function slugify(s: string) {
  return s.normalize("NFD").replace(/[̀-ͯ]/g, "").replace(/đ/gi, "d").toLowerCase().replace(/[^a-z0-9]+/g, "-").replace(/^-+|-+$/g, "").slice(0, 40);
}

function CreateSheet({ base, onClose }: { base: string; onClose: () => void }) {
  const queries = useQueryClient();
  const [name, setName] = useState("");
  const [slug, setSlug] = useState("");
  const s = slug || slugify(name);
  const create = useMutation({
    mutationFn: () => api.identity.createWorkspace({ name, slug: s }),
    onSuccess: () => { void queries.invalidateQueries({ queryKey: ["workspaces-admin"] }); void queries.invalidateQueries({ queryKey: ["me"] }); onClose(); },
  });
  return (
    <Sheet title={t("Tạo workspace")} onClose={onClose}
      footer={<><button className="btn-ghost" onClick={onClose}>{t("Huỷ")}</button><button className="btn-primary" disabled={!name.trim() || !s || create.isPending} onClick={() => create.mutate()}>{t("Tạo workspace")}</button></>}>
      <div className="space-y-3">
        <ErrorBox error={create.error ? errorMessage(create.error) : null} />
        <Field label={t("Tên")}><input className="input" value={name} onChange={(e) => setName(e.target.value)} autoFocus /></Field>
        <Field label="Slug"><input className="input mono" value={s} onChange={(e) => setSlug(slugify(e.target.value))} /></Field>
        {base && s && <div className="flex items-center gap-2 text-xs text-fg-muted"><Globe size={13} /> https://{s}.{base}</div>}
        <p className="text-xs text-fg-subtle">{t("Bạn là owner của workspace mới; thêm thành viên sau khi tạo.")}</p>
      </div>
    </Sheet>
  );
}

function WorkspaceSheet({ w, onClose }: { w: WorkspaceSummary; onClose: () => void }) {
  const queries = useQueryClient();
  const [edit, setEdit] = useState({ name: w.name, slug: w.slug });
  const [invite, setInvite] = useState({ email: "", role: "member" });
  const roles = (useRoles().data?.roles ?? []).map((r) => r.name);
  const [confirm, setConfirm] = useState(false);
  const members = useQuery({ queryKey: ["members", w.workspaceId], queryFn: () => api.identity.listMembers({ workspaceId: w.workspaceId }) });
  const refresh = () => { void queries.invalidateQueries({ queryKey: ["workspaces-admin"] }); void queries.invalidateQueries({ queryKey: ["members", w.workspaceId] }); };
  const save = useMutation({ mutationFn: () => api.identity.updateWorkspace({ workspaceId: w.workspaceId, ...edit }), onSuccess: refresh });
  const role = useMutation({ mutationFn: (x: { email: string; role: string }) => api.identity.setMemberRole({ workspaceId: w.workspaceId, ...x }), onSuccess: () => { setInvite({ email: "", role: "member" }); refresh(); } });
  const drop = useMutation({ mutationFn: (userId: string) => api.identity.removeMember({ workspaceId: w.workspaceId, userId }), onSuccess: refresh });
  const remove = useMutation({ mutationFn: () => api.identity.deleteWorkspace({ workspaceId: w.workspaceId }), onSuccess: () => { refresh(); onClose(); } });
  const err = [save.error, role.error, remove.error, drop.error, members.error].find(Boolean);
  const dirty = edit.name !== w.name || edit.slug !== w.slug;
  return (
    <Sheet title={w.name} subtitle={w.url ? w.url.replace("https://", "") : w.slug} onClose={onClose} wide
      footer={<>
        {w.slug !== "main" && <button className="btn-ghost text-danger" onClick={() => setConfirm(true)}><Trash2 size={14} /> {t("Xoá workspace")}</button>}
        <span className="flex-1" />
        <button className="btn-primary" disabled={!dirty || save.isPending} onClick={() => save.mutate()}>{t("Lưu thay đổi")}</button>
      </>}>
      <div className="space-y-5">
        <ErrorBox error={err ? errorMessage(err) : null} />
        {w.url && <a href={`${w.url}/chat/`} target="_blank" rel="noreferrer" className="inline-flex items-center gap-1.5 text-sm text-primary hover:underline"><ExternalLink size={14} /> {t("Mở Chat của workspace")}</a>}
        <section className="grid gap-3 sm:grid-cols-2">
          <Field label={t("Tên")}><input className="input" value={edit.name} onChange={(e) => setEdit({ ...edit, name: e.target.value })} /></Field>
          <Field label="Slug"><input className="input mono" value={edit.slug} disabled={w.slug === "main"} onChange={(e) => setEdit({ ...edit, slug: slugify(e.target.value) })} /></Field>
        </section>
        {edit.slug !== w.slug && <div className="text-xs text-warning">{t("Đổi slug là đổi địa chỉ: link cũ ngừng mở workspace này.")}</div>}
        <section className="space-y-2">
          <h3 className="text-sm font-semibold">{t("Thành viên ({n})", { n: members.data?.members.length ?? 0 })}</h3>
          <div className="divide-y divide-line rounded-xl border border-line">
            {members.isLoading ? <div className="p-3"><Skeleton rows={3} /></div> : (members.data?.members ?? []).map((m) => (
              <div key={m.userId} className="flex items-center gap-3 px-3 py-2 text-sm">
                <span className="min-w-0 flex-1"><span className="block truncate">{m.name}</span><span className="block truncate text-xs text-fg-muted">{m.email}</span></span>
                <select className="input w-32" value={m.role} onChange={(e) => role.mutate({ email: m.email, role: e.target.value })}>{roles.map((r) => <option key={r}>{r}</option>)}</select>
                <button className="rounded-lg p-1.5 text-fg-muted hover:bg-surface-2 hover:text-danger" aria-label={t("Gỡ khỏi workspace")} onClick={() => drop.mutate(m.userId)}><UserMinus size={15} /></button>
              </div>
            ))}
          </div>
          <div className="flex gap-2">
            <input className="input" type="email" placeholder={t("Email người dùng đã có")} value={invite.email} onChange={(e) => setInvite({ ...invite, email: e.target.value })} />
            <select className="input w-32" value={invite.role} onChange={(e) => setInvite({ ...invite, role: e.target.value })}>{roles.map((r) => <option key={r}>{r}</option>)}</select>
            <button className="btn-ghost shrink-0" disabled={!invite.email.includes("@") || role.isPending} onClick={() => role.mutate(invite)}>{t("Thêm")}</button>
          </div>
        </section>
      </div>
      {confirm && (
        <ConfirmDialog title={t("Xoá workspace {name}?", { name: w.name })} action={t("Xoá workspace")} confirmText={w.slug} busy={remove.isPending} onClose={() => setConfirm(false)} onConfirm={() => remove.mutate()}>
          {t("Workspace biến khỏi mọi danh sách và địa chỉ của nó ngừng hoạt động; dữ liệu được giữ lại để kiểm toán.")}
        </ConfirmDialog>
      )}
    </Sheet>
  );
}
