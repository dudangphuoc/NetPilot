import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { ExternalLink, Settings } from "lucide-react";
import { api, errorMessage, type TaskFeaturePolicy } from "@copilot/client";
import { Card, ErrorBox, PageHeader, RelTime, Skeleton, StatusBadge, t, useCan, useWorkspaceId } from "@copilot/ui";
import { TasksGitHub } from "./TasksGitHub";

const FEATURES: { key: string; label: string; hint: string }[] = [
  { key: "tasks", label: "Quản lý task", hint: "Bật trang Task cho workspace; các tính năng dưới đây cần bật mục này." },
  { key: "tasks-jira", label: "Jira", hint: "Đồng bộ issue với Jira." },
  { key: "tasks-github", label: "GitHub", hint: "Pull request, review và merge trên GitHub." },
  { key: "tasks-history", label: "Lịch sử và release", hint: "Dòng thời gian, ghi chú quyết định, release. Muốn nạp dòng thời gian vào Tri thức (mọi thành viên đọc được), tạo connector loại API đẩy tên tasks-history ở trang Tri thức." },
  { key: "tasks-reports", label: "Template và PDF", hint: "Template theo section và xuất PDF." },
  { key: "tasks-quality", label: "Thống kê chất lượng", hint: "Chỉ số theo tháng cho từng người." },
];

export function Tasks() {
  const ws = useWorkspaceId();
  const can = useCan();
  const queries = useQueryClient();
  const policies = useQuery({ queryKey: ["task-policies", ws], queryFn: () => api.tasks.listTaskPolicies({ workspaceId: ws }), enabled: !!ws });
  const set = useMutation({
    mutationFn: (p: TaskFeaturePolicy) => api.tasks.setTaskPolicy({ workspaceId: ws, feature: p.feature, enabled: !p.enabled, settingsJson: p.settingsJson }),
    onSettled: () => queries.invalidateQueries({ queryKey: ["task-policies", ws] }),
  });
  const byKey = new Map((policies.data?.policies ?? []).map((p) => [p.feature, p]));
  const coreOn = !!byKey.get("tasks")?.enabled;
  return (
    <>
      <PageHeader title={t("Task")} actions={<a className="btn-ghost" href="/tasks/" target="_blank" rel="noopener noreferrer"><ExternalLink size={14} />{t("Mở trang Task")}</a>}>
        {t("Bật hoặc tắt từng tính năng quản lý task cho workspace này. Mặc định tắt.")}
      </PageHeader>
      <ErrorBox error={policies.error ? errorMessage(policies.error) : set.error ? errorMessage(set.error) : null} />
      <Card title={t("Tính năng")}>
        {policies.isLoading ? <Skeleton rows={6} /> : (
          <div className="space-y-2">
            {FEATURES.map((f) => {
              const p = byKey.get(f.key);
              const blocked = f.key !== "tasks" && !coreOn;
              return (
                <div key={f.key} className="flex items-center justify-between gap-3 rounded-md border border-line p-3">
                  <div className="min-w-0">
                    <div className="flex items-center gap-2 font-medium">{t(f.label)}<span className="mono text-xs text-fg-subtle">{f.key}</span></div>
                    <div className="text-xs text-fg-muted">{t(f.hint)}{blocked && p?.enabled ? ` ${t("Chưa có hiệu lực vì Quản lý task đang tắt.")}` : ""}</div>
                    {p?.updatedAt && <div className="text-xs text-fg-subtle">{t("Sửa lần cuối")} <RelTime at={p.updatedAt} /></div>}
                  </div>
                  <div className="flex shrink-0 items-center gap-2">
                    <StatusBadge status={p?.enabled ? "ok" : "cancelled"} />
                    <button className={p?.enabled ? "btn-ghost" : "btn-primary"} disabled={!p || !can("tasks.admin") || set.isPending} onClick={() => p && set.mutate(p)}>
                      {p?.enabled ? t("Tắt") : t("Bật")}
                    </button>
                  </div>
                </div>
              );
            })}
          </div>
        )}
      </Card>
      <Card title={t("Kết nối Jira, GitHub và repo")} className="mt-4">
        <div className="flex flex-wrap items-center justify-between gap-3 text-sm">
          <span className="text-fg-muted">{t("Quản trị task của workspace cấu hình kết nối Jira, chính sách xung đột, cách kết nối GitHub và gắn repo ở trang Task.")}</span>
          <a className="btn-ghost" href="/tasks/settings" target="_blank" rel="noopener noreferrer"><Settings size={14} />{t("Cấu hình Jira, GitHub, repo ở trang Task")}</a>
        </div>
      </Card>
      <TasksGitHub />
    </>
  );
}
