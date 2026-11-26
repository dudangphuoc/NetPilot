import { useQuery } from "@tanstack/react-query";
import { api, errorMessage } from "@copilot/client";
import { Card, Empty, ErrorBox, PageHeader, Skeleton, t } from "@copilot/ui";
import { useWorkspaceId } from "@copilot/ui";
import { ApprovalCard } from "./ApprovalCard";

/** S-04: approval queue of the workspace. */
export function Approvals() {
  const ws = useWorkspaceId();
  const q = useQuery({ queryKey: ["approvals", ws, "pending"], queryFn: () => api.runs.listApprovals({ workspaceId: ws }), refetchInterval: 3000 });
  return (
    <>
      <PageHeader title={t("Duyệt")}>{t("Tool call đang chờ người duyệt trong workspace.")}</PageHeader>
      <ErrorBox error={q.error ? errorMessage(q.error) : null} />
      <Card fill>
        {q.isLoading ? <Skeleton /> : (q.data?.approvals.length ?? 0) === 0 ? <Empty>{t("Không có gì chờ duyệt.")}</Empty> : (
          <div className="space-y-3">{q.data!.approvals.map((a) => <ApprovalCard key={a.id} approval={a} />)}</div>
        )}
      </Card>
    </>
  );
}
