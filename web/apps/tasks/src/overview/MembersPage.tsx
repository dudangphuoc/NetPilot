import { useState } from "react";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { ArrowRightLeft, Trash2, UserPlus } from "lucide-react";
import { api, errorMessage, type PortfolioBulkEntry, type PortfolioMember } from "@copilot/client";
import { Badge, Card, ConfirmDialog, Empty, ErrorBox, PageHeader, Skeleton, t } from "@copilot/ui";
import { roleLabel } from "../ProjectList";
import { assignableRoles, BulkInviteSheet } from "./BulkInviteSheet";
import { HandoverSheet } from "./HandoverSheet";

type Person = { id: string; name: string; email: string; status: string };
type Column = { id: string; key: string; name: string };
type Dialog = "invite" | "remove" | "handover" | null;

const control = "input h-8 w-auto py-0";

function shape(members: PortfolioMember[]) {
  const people = new Map<string, Person>();
  const projects = new Map<string, Column>();
  const roles = new Map<string, string>();
  for (const m of members) {
    if (!people.has(m.userId)) people.set(m.userId, { id: m.userId, name: m.name || m.email, email: m.email, status: m.status });
    if (!projects.has(m.projectId)) projects.set(m.projectId, { id: m.projectId, key: m.projectKey, name: m.projectName });
    roles.set(`${m.userId}:${m.projectId}`, m.role);
  }
  return { people: [...people.values()], projects: [...projects.values()], roles };
}

function toggled(set: Set<string>, id: string): Set<string> {
  const next = new Set(set);
  if (next.has(id)) next.delete(id); else next.add(id);
  return next;
}

export function MembersPage() {
  const queries = useQueryClient();
  const list = useQuery({ queryKey: ["portfolio-members"], queryFn: () => api.tasksPortfolio.listPortfolioMembers({ includeClosed: false }) });
  const [users, setUsers] = useState<Set<string>>(new Set());
  const [projectIds, setProjectIds] = useState<Set<string>>(new Set());
  const [role, setRole] = useState("write");
  const [dialog, setDialog] = useState<Dialog>(null);
  const [note, setNote] = useState("");
  const { people, projects, roles } = shape(list.data?.members ?? []);
  const refresh = () => {
    void queries.invalidateQueries({ queryKey: ["portfolio-members"] });
    void queries.invalidateQueries({ queryKey: ["portfolio-orphaned"] });
  };
  const report = (applied: PortfolioBulkEntry[], skipped: PortfolioBulkEntry[]) => {
    setNote(t("Đã áp dụng {a}, bỏ qua {s}", { a: applied.length, s: skipped.length }));
    refresh();
  };
  const setRoles = useMutation({
    mutationFn: (v: { userIds: string[]; projectIds: string[]; role: string }) => api.tasksPortfolio.bulkSetRole(v),
    onSuccess: (r) => report(r.applied, r.skipped),
  });
  const remove = useMutation({
    mutationFn: () => api.tasksPortfolio.bulkRemove({ userIds: [...users], projectIds: targets }),
    onSuccess: (r) => { setDialog(null); setUsers(new Set()); report(r.applied, r.skipped); },
  });
  const targets = [...projectIds].length ? [...projectIds] : projects.map((p) => p.id);
  const one = users.size === 1 ? people.find((p) => users.has(p.id)) : undefined;
  const busy = setRoles.isPending || remove.isPending;
  const error = list.error ?? setRoles.error ?? remove.error;
  return (
    <div className="min-h-0 flex-1 overflow-y-auto p-4">
      <div className="flex flex-col gap-4">
        <PageHeader title={t("Thành viên")}>{t("Người trong các project bạn quản trị. Chọn người và project để thao tác hàng loạt; không chọn project nghĩa là mọi project.")}</PageHeader>
        <div className="sticky top-0 z-20 flex flex-wrap items-center gap-2 border-b border-line bg-surface pb-2">
          <span className="text-sm text-fg-muted">{t("{u} người · {p} project", { u: users.size, p: projectIds.size || projects.length })}</span>
          <button className="btn-primary h-8" onClick={() => setDialog("invite")}><UserPlus size={14} />{t("Mời")}</button>
          <select className={control} value={role} onChange={(e) => setRole(e.target.value)} aria-label={t("Vai trò")}>
            {assignableRoles.map((r) => <option key={r} value={r}>{roleLabel(r)}</option>)}
          </select>
          <button className="btn-ghost h-8" disabled={users.size === 0 || busy} onClick={() => setRoles.mutate({ userIds: [...users], projectIds: targets, role })}>{t("Đổi vai trò")}</button>
          <button className="btn-ghost h-8" disabled={users.size === 0 || busy} onClick={() => setDialog("remove")}><Trash2 size={14} />{t("Gỡ")}</button>
          <button className="btn-ghost h-8" disabled={!one} onClick={() => setDialog("handover")}><ArrowRightLeft size={14} />{t("Bàn giao")}</button>
          {note && <span className="text-xs text-fg-muted">{note}</span>}
        </div>
        <ErrorBox error={error ? errorMessage(error) : null} />
        {list.isLoading ? <Skeleton rows={5} /> : people.length === 0 ? <Empty>{t("Bạn chưa quản trị project nào.")}</Empty> : (
          <div className="overflow-x-auto rounded-lg border border-line">
            <table className="w-full text-sm">
              <thead className="bg-surface-2 text-xs text-fg-muted">
                <tr>
                  <th className="w-8 px-3 py-2"><input type="checkbox" aria-label={t("Chọn tất cả")} checked={users.size === people.length}
                    onChange={() => setUsers(users.size === people.length ? new Set() : new Set(people.map((p) => p.id)))} /></th>
                  <th className="px-3 py-2 text-left">{t("Người")}</th>
                  {projects.map((p) => (
                    <th key={p.id} className="px-3 py-2 text-left" title={p.name}>
                      <label className="flex items-center gap-1.5"><input type="checkbox" checked={projectIds.has(p.id)} onChange={() => setProjectIds(toggled(projectIds, p.id))} />
                        <span className="mono">{p.key}</span></label>
                    </th>
                  ))}
                </tr>
              </thead>
              <tbody>
                {people.map((u) => (
                  <tr key={u.id} className="border-t border-line">
                    <td className="px-3 py-1.5"><input type="checkbox" aria-label={u.name} checked={users.has(u.id)} onChange={() => setUsers(toggled(users, u.id))} /></td>
                    <td className="px-3 py-1.5">
                      <div className="flex items-center gap-2">
                        <span className="truncate font-medium">{u.name}</span>
                        {u.status === "offboarded" && <Badge tone="rose">{t("đã nghỉ")}</Badge>}
                        {u.status === "pending" && <Badge tone="amber">{t("Chờ duyệt")}</Badge>}
                      </div>
                      <div className="truncate text-xs text-fg-subtle">{u.email}</div>
                    </td>
                    {projects.map((p) => {
                      const current = roles.get(`${u.id}:${p.id}`);
                      return (
                        <td key={p.id} className="px-3 py-1.5">
                          {!current ? <span className="text-fg-subtle">—</span> : current === "owner" ? <Badge>{roleLabel("owner")}</Badge> : (
                            <select className={control} value={current} disabled={busy} aria-label={`${u.name} ${p.key}`}
                              onChange={(e) => setRoles.mutate({ userIds: [u.id], projectIds: [p.id], role: e.target.value })}>
                              {assignableRoles.map((r) => <option key={r} value={r}>{roleLabel(r)}</option>)}
                            </select>
                          )}
                        </td>
                      );
                    })}
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        )}
        <OrphanedWork />
      </div>
      {dialog === "invite" && <BulkInviteSheet projects={projects} initial={[...projectIds]} onClose={() => setDialog(null)} onDone={(r) => report(r.applied, r.skipped)} />}
      {dialog === "handover" && one && (
        <HandoverSheet from={one} people={people.filter((p) => p.status === "active")} projectIds={[...projectIds]} onClose={() => setDialog(null)}
          onDone={(r) => { setNote(t("Đã bàn giao {n} task", { n: r.itemsMoved })); refresh(); }} />
      )}
      {dialog === "remove" && (
        <ConfirmDialog title={t("Gỡ thành viên")} action={t("Gỡ")} busy={remove.isPending} onConfirm={() => remove.mutate()} onClose={() => setDialog(null)}>
          {t("Gỡ {u} người khỏi {p} project. Chủ sở hữu được giữ nguyên.", { u: users.size, p: projectIds.size || projects.length })}
        </ConfirmDialog>
      )}
    </div>
  );
}

function OrphanedWork() {
  const list = useQuery({ queryKey: ["portfolio-orphaned"], queryFn: () => api.tasksAccess.listOrphanedWork({ projectIds: [] }) });
  const rows = list.data?.work ?? [];
  return (
    <Card title={t("Việc treo")}>
      <ErrorBox error={list.error ? errorMessage(list.error) : null} />
      {list.isLoading ? <Skeleton rows={2} /> : rows.length === 0 ? <Empty>{t("Không có việc treo.")}</Empty> : (
        <table className="w-full text-sm">
          <thead className="text-xs text-fg-muted">
            <tr><th className="py-1.5 text-left">{t("Project")}</th><th className="py-1.5 text-left">{t("Loại")}</th><th className="py-1.5 text-left">{t("Tiêu đề")}</th><th className="py-1.5 text-left">{t("Người")}</th></tr>
          </thead>
          <tbody>
            {rows.map((w) => (
              <tr key={`${w.kind}:${w.refId}:${w.projectId}`} className="border-t border-line">
                <td className="mono py-1.5 text-xs">{w.projectKey}</td>
                <td className="py-1.5">{w.kind}</td>
                <td className="py-1.5">{w.title}</td>
                <td className="py-1.5">{w.userName} <Badge tone="rose">{t("đã nghỉ")}</Badge></td>
              </tr>
            ))}
          </tbody>
        </table>
      )}
    </Card>
  );
}
