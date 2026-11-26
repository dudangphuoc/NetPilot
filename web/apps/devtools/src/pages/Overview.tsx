import { useQuery } from "@tanstack/react-query";
import { Link } from "@tanstack/react-router";
import { api } from "@copilot/client";
import { Card, PageHeader, RelTime, ShortId, Stat, StatusBadge, t, locale } from "@copilot/ui";
import { useWorkspaceId } from "@copilot/ui";

/** S-01: what needs attention now. */
export function Overview() {
  const ws = useWorkspaceId();
  const runs = useQuery({ queryKey: ["runs", ws, ""], queryFn: () => api.runs.listRuns({ workspaceId: ws, limit: 200 }), refetchInterval: 5000 });
  const approvals = useQuery({ queryKey: ["approvals", ws, "pending"], queryFn: () => api.runs.listApprovals({ workspaceId: ws }), refetchInterval: 5000 });
  const gov = useQuery({ queryKey: ["governance", ws], queryFn: () => api.governance.getGovernance({ workspaceId: ws }) });
  const list = runs.data?.runs ?? [];
  const hourAgo = Date.now() / 1000 - 3600;
  const failed = list.filter((r) => r.status === "failed" && Number(r.updatedAt?.seconds ?? 0) > hourAgo).length;
  const tokens = list.reduce((s, r) => s + Number(r.inputTokens + r.outputTokens), 0);
  return (
    <>
      <PageHeader title={t("Tổng quan")} />
      <div className="mb-4 grid grid-cols-2 gap-3 md:grid-cols-5">
        <Stat label={t("Đang chạy")} value={list.filter((r) => r.status === "running").length} />
        <Stat label={t("Chờ duyệt")} value={approvals.data?.approvals.length ?? "—"} tone={(approvals.data?.approvals.length ?? 0) > 0 ? "warning" : undefined} />
        <Stat label={t("Lỗi 1 giờ qua")} value={failed} tone={failed > 0 ? "danger" : undefined} />
        <Stat label={t("Token (200 run gần nhất)")} value={tokens.toLocaleString(locale())} />
        <Stat label="Kill-switch" value={gov.data?.workspaceKilled || gov.data?.instanceKilled ? t("BẬT") : t("tắt")} tone={gov.data?.workspaceKilled || gov.data?.instanceKilled ? "danger" : "success"} />
      </div>
      <Card title={t("Run gần đây")} actions={<Link to="/sessions" className="text-sm text-primary">{t("Tất cả →")}</Link>}>
        <table className="w-full text-sm">
          <tbody>
            {list.slice(0, 10).map((r) => (
              <tr key={r.id} className="border-t border-line">
                <td className="py-1.5"><Link to="/sessions/$runId" params={{ runId: r.id }}><ShortId id={r.id} /></Link></td>
                <td>{r.agent}@{r.agentVersion}</td>
                <td><StatusBadge status={r.status} /></td>
                <td className="text-right text-fg-muted"><RelTime at={r.updatedAt} /></td>
              </tr>
            ))}
          </tbody>
        </table>
      </Card>
    </>
  );
}
