import { useQuery } from "@tanstack/react-query";
import { api, errorMessage } from "@copilot/client";
import { Badge, ErrorBox, RelTime, Skeleton, t, useWorkspaceId } from "@copilot/ui";

function RunStatus({ status }: { status: string }) {
  if (status === "succeeded") return <Badge tone="emerald">{t("Thành công")}</Badge>;
  if (status === "running") return <Badge tone="sky">{t("Đang chạy")}</Badge>;
  if (status === "partial") return <Badge tone="amber">{t("Một phần")}</Badge>;
  return <Badge tone="rose">{t("Thất bại")}</Badge>;
}

export function SettingsJiraRuns({ connectionId }: { connectionId: string }) {
  const ws = useWorkspaceId();
  const runs = useQuery({
    queryKey: ["jira-runs", ws, connectionId],
    queryFn: () => api.tasksJira.listJiraSyncRuns({ workspaceId: ws, connectionId, limit: 20 }),
    refetchInterval: (q) => q.state.data?.runs.some((r) => r.status === "running") ? 3000 : false,
  });
  const rows = runs.data?.runs ?? [];
  return (
    <div className="mt-3 overflow-x-auto border-t border-line pt-2">
      <ErrorBox error={runs.error ? errorMessage(runs.error) : null} />
      {runs.isLoading ? <Skeleton rows={2} /> : rows.length === 0 ? <div className="text-xs text-fg-subtle">{t("Chưa có lần đồng bộ nào.")}</div> : (
        <table className="w-full text-xs">
          <thead className="text-fg-subtle">
            <tr><th className="py-1 text-left">{t("Bắt đầu")}</th><th className="text-left">{t("Nguồn")}</th><th className="text-left">{t("Trạng thái")}</th>
              <th className="text-right">{t("Tạo")}</th><th className="text-right">{t("Sửa")}</th><th className="text-right">{t("Không đổi")}</th><th className="text-right">{t("Lỗi")}</th></tr>
          </thead>
          <tbody>
            {rows.map((r) => (
              <tr key={r.id} className="border-t border-line align-top">
                <td className="py-1"><RelTime at={r.startedAt} /></td>
                <td>{r.trigger === "manual" ? t("Tay") : t("Lịch")}</td>
                <td><RunStatus status={r.status} />{r.error && <div className="text-danger">{r.error}</div>}</td>
                <td className="text-right mono">{r.created}</td><td className="text-right mono">{r.updated}</td>
                <td className="text-right mono">{r.unchanged}</td><td className="text-right mono">{r.failed}</td>
              </tr>
            ))}
          </tbody>
        </table>
      )}
    </div>
  );
}
