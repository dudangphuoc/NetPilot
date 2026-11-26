import { useState } from "react";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { api, errorMessage } from "@copilot/client";
import { Card, ErrorBox, Field, PageHeader, RelTime, StatusBadge, t } from "@copilot/ui";
import { useSession, useWorkspaceId } from "@copilot/ui";

/** S-05: workspace / instance kill switch and its history (from the audit log). */
export function KillSwitch() {
  const ws = useWorkspaceId();
  const { me } = useSession();
  const [reason, setReason] = useState("");
  const queries = useQueryClient();
  const gov = useQuery({ queryKey: ["governance", ws], queryFn: () => api.governance.getGovernance({ workspaceId: ws }) });
  const audit = useQuery({ queryKey: ["audit", ws], queryFn: () => api.governance.listAudit({ workspaceId: ws, limit: 200 }) });
  const set = useMutation({
    mutationFn: ({ instance, active }: { instance: boolean; active: boolean }) => api.governance.setKillSwitch({ workspaceId: instance ? "" : ws, active, reason }),
    onSuccess: () => setReason(""),
    onSettled: () => queries.invalidateQueries(),
  });
  const history = (audit.data?.entries ?? []).filter((a) => a.action.startsWith("gov.KillSwitch"));
  const Switch = ({ instance, on }: { instance: boolean; on: boolean }) => (
    <div className="flex items-center justify-between rounded-md border border-line p-3">
      <div><div className="font-medium">{instance ? t("Toàn instance") : t("Workspace này")}</div><div className="text-xs text-fg-muted">{t("Chặn run mới, resume và mọi tool call.")}</div></div>
      <div className="flex items-center gap-2">
        <StatusBadge status={on ? "failed" : "ok"} />
        <button className={on ? "btn-ghost" : "btn-danger"} disabled={!reason.trim() || set.isPending} onClick={() => set.mutate({ instance, active: !on })}>{on ? t("Tắt") : t("Bật kill-switch")}</button>
      </div>
    </div>
  );
  return (
    <>
      <PageHeader title={t("Sự cố & kill-switch")} />
      <ErrorBox error={set.error ? errorMessage(set.error) : null} />
      <Card title={t("Công tắc")} className="mb-4">
        <Field label={t("Lý do (bắt buộc, ghi audit)")}><input className="input mb-3" value={reason} onChange={(e) => setReason(e.target.value)} placeholder={t("vd. agent gọi tool sai hàng loạt")} /></Field>
        <div className="space-y-2">
          <Switch instance={false} on={!!gov.data?.workspaceKilled} />
          {me.isInstanceAdmin && <Switch instance on={!!gov.data?.instanceKilled} />}
        </div>
      </Card>
      <Card fill title={t("Lịch sử")}>
        <table className="w-full text-sm"><tbody>
          {history.map((a) => <tr key={a.id} className="border-t border-line"><td className="py-1.5">{a.action.endsWith("On") ? t("Bật") : t("Tắt")}</td><td>{a.target}</td><td className="text-fg-muted">{JSON.parse(a.detailJson).reason}</td><td className="text-right"><RelTime at={a.at} /></td></tr>)}
        </tbody></table>
      </Card>
    </>
  );
}
