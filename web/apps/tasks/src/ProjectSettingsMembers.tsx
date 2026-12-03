import { useState } from "react";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { api, errorMessage, type ProjectInvite, type ProjectJoinRequest, type TaskProjectMember } from "@copilot/client";
import { Badge, Card, ConfirmDialog, Empty, ErrorBox, isEmail, isPersonName, RelTime, Skeleton, t, useSession } from "@copilot/ui";
import { useProject } from "./ProjectScope";
import { useProjectCan } from "./projectCan";
import { roleLabel } from "./ProjectList";
import { OffboardedBadge } from "./access/useOffboarded";

const roles = ["read", "write", "admin"] as const;

const stateTone: Record<string, "slate" | "sky" | "emerald" | "rose" | "amber"> = {
  pending: "sky", accepted: "emerald", approved: "emerald", revoked: "slate", rejected: "rose", expired: "amber", cancelled: "slate",
};

const stateLabels: Record<string, string> = {
  pending: "Đang chờ", accepted: "Đã nhận", approved: "Đã duyệt", revoked: "Đã thu hồi", rejected: "Đã từ chối", expired: "Hết hạn", cancelled: "Đã huỷ",
};

const actionLabels: Record<string, string> = {
  invite_created: "Tạo lời mời", invite_revoked: "Thu hồi lời mời", invite_accepted: "Nhận lời mời", request_created: "Gửi yêu cầu",
  request_approved: "Duyệt yêu cầu", request_rejected: "Từ chối yêu cầu", request_cancelled: "Huỷ yêu cầu", role_changed: "Đổi vai trò",
  member_removed: "Gỡ thành viên", owner_transferred: "Chuyển chủ sở hữu", offboarded: "Đã nghỉ", handover: "Bàn giao",
  published: "Bật công khai", unpublished: "Tắt công khai",
};

function useRefresh(projectId: string) {
  const queries = useQueryClient();
  return () => {
    for (const key of ["task-project-members", "project-invites", "project-join-requests", "project-access-audit", "task-project"]) {
      void queries.invalidateQueries({ queryKey: [key, projectId] });
    }
  };
}

export function ProjectSettingsMembers() {
  const project = useProject();
  return <>
    <Members />
    <InviteForm projectId={project.id} />
    <Invites projectId={project.id} />
    <JoinRequests projectId={project.id} />
    {project.myRole === "owner" && <JoinCode projectId={project.id} />}
    <Audit projectId={project.id} />
  </>;
}

function Members() {
  const project = useProject();
  const members = useQuery({ queryKey: ["task-project-members", project.id], queryFn: () => api.tasks.listProjectMembers({ projectId: project.id }) });
  const rows = members.data?.members ?? [];
  return (
    <Card title={t("Thành viên")}>
      <ErrorBox error={members.error ? errorMessage(members.error) : null} />
      {members.isLoading ? <Skeleton rows={3} /> : rows.length === 0 ? <Empty>{t("Chưa có thành viên.")}</Empty> : (
        <div className="divide-y divide-line">{rows.map((m) => <MemberRow key={m.userId} member={m} />)}</div>
      )}
    </Card>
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
  const can = useProjectCan();
  const { me } = useSession();
  const refresh = useRefresh(project.id);
  const [transfer, setTransfer] = useState(false);
  const setRole = useMutation({
    mutationFn: (role: string) => {
      const request = { projectId: project.id, email: m.email, role };
      return api.tasks.setProjectMember(request);
    },
    onSuccess: refresh,
  });
  const remove = useMutation({ mutationFn: () => api.tasks.removeProjectMember({ projectId: project.id, userId: m.userId }), onSuccess: refresh });
  const move = useMutation({ mutationFn: () => api.tasks.transferProjectOwner({ projectId: project.id, userId: m.userId }), onSuccess: () => { setTransfer(false); refresh(); } });
  const owner = m.role === "owner";
  const admin = can("tasks.admin");
  const error = setRole.error ?? remove.error ?? move.error;
  return (
    <div className="flex flex-col gap-1 py-2 text-sm">
      <div className="flex flex-wrap items-center gap-2">
        <span className="flex min-w-0 flex-1 items-center gap-2 truncate">
          <span className="font-medium">{m.name || m.email}</span>
          <span className="text-xs text-fg-subtle">{m.email}</span>
          <OffboardedBadge userId={m.userId} />
        </span>
        {owner ? <Badge tone="violet">{roleLabel("owner")}</Badge> : <>
          <div className="w-36"><RoleSelect value={m.role} disabled={!admin || setRole.isPending} onChange={(r) => setRole.mutate(r)} /></div>
          {project.myRole === "owner" && <button className="btn-ghost text-xs" onClick={() => setTransfer(true)}>{t("Chuyển chủ sở hữu")}</button>}
          {admin && m.userId !== me.userId && <button className="btn-ghost text-xs text-danger" disabled={remove.isPending} onClick={() => remove.mutate()}>{t("Gỡ")}</button>}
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

function InviteForm({ projectId }: { projectId: string }) {
  const can = useProjectCan();
  const refresh = useRefresh(projectId);
  const [name, setName] = useState("");
  const [email, setEmail] = useState("");
  const [role, setRole] = useState<string>("write");
  const [link, setLink] = useState("");
  const nameOk = isPersonName(name);
  const emailOk = isEmail(email);
  const invite = useMutation({
    mutationFn: () => api.tasksAccess.inviteProjectMember({ projectId, name: name.trim(), email: email.trim(), role }),
    onSuccess: (r) => { setName(""); setEmail(""); setLink(`${location.origin}${r.link}`); refresh(); },
  });
  if (!can("tasks.admin")) return null;
  return (
    <Card title={t("Thêm")}>
      <form className="flex flex-col gap-2 text-sm" onSubmit={(e) => { e.preventDefault(); if (nameOk && emailOk) invite.mutate(); }}>
        <ErrorBox error={invite.error ? errorMessage(invite.error) : null} />
        <div className="grid gap-2 sm:grid-cols-[minmax(0,1fr)_minmax(0,1fr)_12rem_auto]">
          <div>
            <input className="input" placeholder={t("Tên")} value={name} onChange={(e) => setName(e.target.value)} aria-label={t("Tên")} maxLength={80} required />
            {name !== "" && !nameOk && <div className="mt-1 text-xs text-danger">{t("Tên 1–80 ký tự.")}</div>}
          </div>
          <div>
            <input className="input" type="email" placeholder="Email" value={email} onChange={(e) => setEmail(e.target.value)} aria-label="Email" required />
            {email !== "" && !emailOk && <div className="mt-1 text-xs text-danger">{t("Email không hợp lệ.")}</div>}
          </div>
          <RoleSelect value={role} onChange={setRole} />
          <button className="btn-primary" disabled={!nameOk || !emailOk || invite.isPending}>{t("Mời")}</button>
        </div>
        {link && <CopyLink link={link} />}
      </form>
    </Card>
  );
}

function CopyLink({ link }: { link: string }) {
  return (
    <div className="flex flex-wrap items-center gap-2">
      <code className="input mono w-auto min-w-0 flex-1 select-all break-all text-xs">{link}</code>
      <button type="button" className="btn-ghost" onClick={() => void navigator.clipboard.writeText(link)}>{t("Chép link")}</button>
    </div>
  );
}

function Invites({ projectId }: { projectId: string }) {
  const can = useProjectCan();
  const refresh = useRefresh(projectId);
  const list = useQuery({ queryKey: ["project-invites", projectId], queryFn: () => api.tasksAccess.listProjectInvites({ projectId }) });
  const revoke = useMutation({ mutationFn: (inviteId: string) => api.tasksAccess.revokeProjectInvite({ projectId, inviteId }), onSuccess: refresh });
  const rows = list.data?.invites ?? [];
  return (
    <Card title={t("Lời mời")}>
      <ErrorBox error={list.error ? errorMessage(list.error) : revoke.error ? errorMessage(revoke.error) : null} />
      {list.isLoading ? <Skeleton rows={2} /> : rows.length === 0 ? <Empty>{t("Chưa có lời mời.")}</Empty> : (
        <div className="divide-y divide-line">
          {rows.map((i) => <InviteRow key={i.id} invite={i} busy={revoke.isPending} onRevoke={can("tasks.admin") ? () => revoke.mutate(i.id) : undefined} />)}
        </div>
      )}
    </Card>
  );
}

function InviteRow({ invite: i, busy, onRevoke }: { invite: ProjectInvite; busy: boolean; onRevoke?: () => void }) {
  return (
    <div className="flex flex-wrap items-center gap-2 py-2 text-sm">
      <span className="min-w-0 flex-1 truncate"><span className="font-medium">{i.name}</span> <span className="text-xs text-fg-subtle">{i.email}</span></span>
      <Badge>{roleLabel(i.role)}</Badge>
      <Badge tone={stateTone[i.state] ?? "slate"}>{t(stateLabels[i.state] ?? i.state)}</Badge>
      <span className="text-xs text-fg-subtle">{t("Hết hạn")} <RelTime at={i.expiresAt} /></span>
      {onRevoke && i.state === "pending" && <button className="btn-ghost text-xs text-danger" disabled={busy} onClick={onRevoke}>{t("Thu hồi")}</button>}
    </div>
  );
}

function JoinRequests({ projectId }: { projectId: string }) {
  const list = useQuery({ queryKey: ["project-join-requests", projectId], queryFn: () => api.tasksAccess.listProjectJoinRequests({ projectId }) });
  const rows = list.data?.requests ?? [];
  return (
    <Card title={t("Yêu cầu tham gia")}>
      <ErrorBox error={list.error ? errorMessage(list.error) : null} />
      {list.isLoading ? <Skeleton rows={2} /> : rows.length === 0 ? <Empty>{t("Chưa có yêu cầu.")}</Empty> : (
        <div className="divide-y divide-line">{rows.map((r) => <RequestRow key={r.id} projectId={projectId} request={r} />)}</div>
      )}
    </Card>
  );
}

function RequestRow({ projectId, request: r }: { projectId: string; request: ProjectJoinRequest }) {
  const can = useProjectCan();
  const refresh = useRefresh(projectId);
  const [role, setRole] = useState(r.role);
  const decide = useMutation({
    mutationFn: (approve: boolean) => api.tasksAccess.decideProjectJoinRequest({ requestId: r.id, approve, role: approve ? role : "" }),
    onSuccess: refresh,
  });
  const open = r.state === "pending" && can("tasks.admin");
  return (
    <div className="flex flex-col gap-1 py-2 text-sm">
      <div className="flex flex-wrap items-center gap-2">
        <span className="min-w-0 flex-1 truncate"><span className="font-medium">{r.userName}</span> <span className="text-xs text-fg-subtle">{r.userEmail}</span></span>
        <span className="text-xs text-fg-subtle"><RelTime at={r.createdAt} /></span>
        {open ? <>
          <select className="input w-32" value={role} onChange={(e) => setRole(e.target.value)} aria-label={t("Vai trò")}>
            {(["read", "write"] as const).map((x) => <option key={x} value={x}>{roleLabel(x)}</option>)}
          </select>
          <button className="btn-primary" disabled={decide.isPending} onClick={() => decide.mutate(true)}>{t("Duyệt")}</button>
          <button className="btn-ghost text-danger" disabled={decide.isPending} onClick={() => decide.mutate(false)}>{t("Từ chối")}</button>
        </> : <Badge tone={stateTone[r.state] ?? "slate"}>{t(stateLabels[r.state] ?? r.state)}</Badge>}
      </div>
      {r.message && <div className="text-xs text-fg-muted">{r.message}</div>}
      <ErrorBox error={decide.error ? errorMessage(decide.error) : null} />
    </div>
  );
}

function JoinCode({ projectId }: { projectId: string }) {
  const queries = useQueryClient();
  const code = useQuery({ queryKey: ["project-join-code", projectId], queryFn: () => api.tasksAccess.getProjectJoinCode({ projectId }) });
  const rotate = useMutation({
    mutationFn: (enabled: boolean) => api.tasksAccess.rotateProjectJoinCode({ projectId, enabled }),
    onSuccess: (r) => queries.setQueryData(["project-join-code", projectId], { joinCode: r.joinCode }),
  });
  const value = code.data?.joinCode ?? "";
  const link = value ? `${location.origin}/tasks/join/${value}` : "";
  return (
    <Card title={t("Mã tham gia")} actions={
      <div className="flex gap-2">
        <button className="btn-ghost" disabled={rotate.isPending} onClick={() => rotate.mutate(true)}>{value ? t("Đổi mã") : t("Bật")}</button>
        {value && <button className="btn-ghost text-danger" disabled={rotate.isPending} onClick={() => rotate.mutate(false)}>{t("Tắt")}</button>}
      </div>
    }>
      <ErrorBox error={code.error ? errorMessage(code.error) : rotate.error ? errorMessage(rotate.error) : null} />
      {code.isLoading ? <Skeleton rows={1} /> : value ? <CopyLink link={link} /> : <Empty>{t("Đang tắt.")}</Empty>}
    </Card>
  );
}

function Audit({ projectId }: { projectId: string }) {
  const list = useQuery({ queryKey: ["project-access-audit", projectId], queryFn: () => api.tasksAccess.listProjectAccessAudit({ projectId, limit: 100 }) });
  const rows = list.data?.entries ?? [];
  return (
    <Card title={t("Nhật ký")}>
      <ErrorBox error={list.error ? errorMessage(list.error) : null} />
      {list.isLoading ? <Skeleton rows={3} /> : rows.length === 0 ? <Empty>{t("Chưa có thay đổi.")}</Empty> : (
        <div className="divide-y divide-line">
          {rows.map((e) => (
            <div key={e.id} className="flex flex-wrap items-center gap-2 py-1.5 text-sm">
              <span className="w-28 shrink-0 text-xs text-fg-subtle"><RelTime at={e.createdAt} /></span>
              <span className="font-medium">{e.actorName || "—"}</span>
              <span className="text-fg-muted">{t(actionLabels[e.action] ?? e.action)}</span>
              <span className="min-w-0 flex-1 truncate">{e.targetName || e.targetEmail}</span>
              {e.role && <Badge>{roleLabel(e.role)}</Badge>}
            </div>
          ))}
        </div>
      )}
    </Card>
  );
}
