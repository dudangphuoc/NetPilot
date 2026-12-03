import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { useNavigate } from "@tanstack/react-router";
import { api, errorMessage } from "@copilot/client";
import { Badge, Card, Empty, ErrorBox, RelTime, Skeleton, t } from "@copilot/ui";
import { roleLabel } from "../ProjectList";

const stateLabels: Record<string, string> = {
  pending: "Đang chờ", accepted: "Đã nhận", approved: "Đã duyệt", revoked: "Đã thu hồi", rejected: "Đã từ chối", expired: "Hết hạn", cancelled: "Đã huỷ",
};

export function MeInvites() {
  return <>
    <MyInvites />
    <MyRequests />
  </>;
}

function MyInvites() {
  const navigate = useNavigate();
  const queries = useQueryClient();
  const list = useQuery({ queryKey: ["my-invites"], queryFn: () => api.tasksAccess.listMyInvites({}) });
  const rows = list.data?.invites ?? [];
  const open = (projectId: string) => {
    void queries.invalidateQueries({ queryKey: ["task-projects"] });
    void navigate({ to: "/p/$projectId", params: { projectId } });
  };
  return (
    <Card title={t("Lời mời của tôi")}>
      <ErrorBox error={list.error ? errorMessage(list.error) : null} />
      {list.isLoading ? <Skeleton rows={2} /> : rows.length === 0 ? <Empty>{t("Chưa có lời mời.")}</Empty> : (
        <div className="divide-y divide-line">
          {rows.map((i) => (
            <div key={i.id} className="flex flex-wrap items-center gap-2 py-2 text-sm">
              <span className="mono text-xs text-fg-subtle">{i.projectKey}</span>
              <span className="min-w-0 flex-1 truncate font-medium">{i.projectName}</span>
              <Badge>{roleLabel(i.role)}</Badge>
              <Badge tone={i.state === "pending" ? "sky" : "slate"}>{t(stateLabels[i.state] ?? i.state)}</Badge>
              <span className="text-xs text-fg-subtle">{t("Hết hạn")} <RelTime at={i.expiresAt} /></span>
              {i.state === "accepted" && <button className="btn-ghost text-xs" onClick={() => open(i.projectId)}>{t("Mở project")}</button>}
            </div>
          ))}
        </div>
      )}
    </Card>
  );
}

function MyRequests() {
  const queries = useQueryClient();
  const list = useQuery({ queryKey: ["my-join-requests"], queryFn: () => api.tasksAccess.listMyJoinRequests({}) });
  const cancel = useMutation({
    mutationFn: (requestId: string) => api.tasksAccess.cancelMyJoinRequest({ requestId }),
    onSuccess: () => void queries.invalidateQueries({ queryKey: ["my-join-requests"] }),
  });
  const rows = list.data?.requests ?? [];
  return (
    <Card title={t("Yêu cầu tham gia của tôi")}>
      <ErrorBox error={list.error ? errorMessage(list.error) : cancel.error ? errorMessage(cancel.error) : null} />
      {list.isLoading ? <Skeleton rows={2} /> : rows.length === 0 ? <Empty>{t("Chưa có yêu cầu.")}</Empty> : (
        <div className="divide-y divide-line">
          {rows.map((r) => (
            <div key={r.id} className="flex flex-wrap items-center gap-2 py-2 text-sm">
              <span className="mono text-xs text-fg-subtle">{r.projectKey}</span>
              <span className="min-w-0 flex-1 truncate font-medium">{r.projectName}</span>
              <Badge>{roleLabel(r.role)}</Badge>
              <Badge tone={r.state === "pending" ? "sky" : "slate"}>{t(stateLabels[r.state] ?? r.state)}</Badge>
              <span className="text-xs text-fg-subtle"><RelTime at={r.createdAt} /></span>
              {r.state === "pending" && <button className="btn-ghost text-xs text-danger" disabled={cancel.isPending} onClick={() => cancel.mutate(r.id)}>{t("Huỷ")}</button>}
            </div>
          ))}
        </div>
      )}
    </Card>
  );
}
