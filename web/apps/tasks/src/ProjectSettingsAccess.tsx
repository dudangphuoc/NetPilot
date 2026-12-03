import { useState } from "react";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { api, errorMessage, type TaskProjectMember } from "@copilot/client";
import { Badge, Card, ConfirmDialog, Empty, ErrorBox, Skeleton, t, useSession } from "@copilot/ui";
import { useProject } from "./ProjectScope";
import { roleLabel } from "./ProjectList";

const roles = ["read", "write", "admin"] as const;

function useMembers(projectId: string) {
  return useQuery({ queryKey: ["task-project-members", projectId], queryFn: () => api.tasks.listProjectMembers({ projectId }) });
}

export function ProjectSettingsAccess() {
  const project = useProject();
  const members = useMembers(project.id);
  const rows = members.data?.members ?? [];
  return <>
    <Card title={t("Mời cộng tác viên")}><Invite projectId={project.id} /></Card>
    <Card title={t("Quản lý quyền truy cập")}>
      <ErrorBox error={members.error ? errorMessage(members.error) : null} />
      {members.isLoading ? <Skeleton rows={3} /> : rows.length === 0 ? <Empty>{t("Chưa có thành viên.")}</Empty> : (
        <div className="divide-y divide-line">{rows.map((m) => <MemberRow key={m.userId} member={m} />)}</div>
      )}
      <div className="mt-3 text-xs text-fg-subtle">{t("Đọc: xem task. Ghi: tạo và sửa task, giá trị trường, iteration. Quản trị: mọi cài đặt của project.")}</div>
    </Card>
  </>;
}

function Invite({ projectId }: { projectId: string }) {
  const queries = useQueryClient();
  const [email, setEmail] = useState("");
  const [role, setRole] = useState<string>("write");
  const add = useMutation({
    mutationFn: () => api.tasks.setProjectMember({ projectId, email: email.trim(), role }),
    onSuccess: () => { setEmail(""); void queries.invalidateQueries({ queryKey: ["task-project-members", projectId] }); },
  });
  return (
    <form className="space-y-2 text-sm" onSubmit={(e) => { e.preventDefault(); add.mutate(); }}>
      <ErrorBox error={add.error ? errorMessage(add.error) : null} />
      <div className="grid gap-2 sm:grid-cols-[1fr_10rem_auto]">
        <input className="input" type="email" placeholder={t("Email tài khoản")} value={email} onChange={(e) => setEmail(e.target.value)} aria-label={t("Email tài khoản")} />
        <RoleSelect value={role} onChange={setRole} />
        <button className="btn-primary" disabled={!email.includes("@") || add.isPending}>{t("Mời")}</button>
      </div>
      <div className="text-xs text-fg-subtle">{t("Người được mời phải có tài khoản trên máy chủ này.")}</div>
    </form>
  );
}

function RoleSelect({ value, onChange, disabled }: { value: string; onChange: (v: string) => void; disabled?: boolean }) {
  return (
    <select className="input" value={value} disabled={disabled} onChange={(e) => onChange(e.target.value)} aria-label={t("Vai trò")}>
      {roles.map((r) => <option key={r} value={r}>{roleLabel(r)}</option>)}
    </select>
  );
}

function MemberRow({ member: m }: { member: TaskProjectMember }) {
  const project = useProject();
  const { me } = useSession();
  const queries = useQueryClient();
  const [transfer, setTransfer] = useState(false);
  const refresh = () => {
    void queries.invalidateQueries({ queryKey: ["task-project-members", project.id] });
    void queries.invalidateQueries({ queryKey: ["task-project", project.id] });
  };
  const setRole = useMutation({ mutationFn: (role: string) => api.tasks.setProjectMember({ projectId: project.id, email: m.email, role }), onSuccess: refresh });
  const remove = useMutation({ mutationFn: () => api.tasks.removeProjectMember({ projectId: project.id, userId: m.userId }), onSuccess: refresh });
  const move = useMutation({ mutationFn: () => api.tasks.transferProjectOwner({ projectId: project.id, userId: m.userId }), onSuccess: () => { setTransfer(false); refresh(); } });
  const owner = m.role === "owner";
  const error = setRole.error ?? remove.error ?? move.error;
  return (
    <div className="space-y-1 py-2 text-sm">
      <div className="flex flex-wrap items-center gap-2">
        <span className="min-w-0 flex-1 truncate"><span className="font-medium">{m.name || m.email}</span> <span className="text-xs text-fg-subtle">{m.email}</span></span>
        {owner ? <Badge tone="violet">{roleLabel("owner")}</Badge> : <>
          <div className="w-36"><RoleSelect value={m.role} disabled={setRole.isPending} onChange={(r) => setRole.mutate(r)} /></div>
          {project.myRole === "owner" && <button className="btn-ghost text-xs" onClick={() => setTransfer(true)}>{t("Chuyển chủ sở hữu")}</button>}
          {m.userId !== me.userId && <button className="btn-ghost text-xs text-danger" disabled={remove.isPending} onClick={() => remove.mutate()}>{t("Gỡ")}</button>}
        </>}
      </div>
      <ErrorBox error={error ? errorMessage(error) : null} />
      {transfer && (
        <ConfirmDialog title={t("Chuyển chủ sở hữu")} action={t("Chuyển")} busy={move.isPending} onConfirm={() => move.mutate()} onClose={() => setTransfer(false)}>
          {t("{name} trở thành chủ sở hữu; bạn giữ vai Quản trị.", { name: m.name || m.email })}
        </ConfirmDialog>
      )}
    </div>
  );
}
