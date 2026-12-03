import { useQuery } from "@tanstack/react-query";
import { api, errorMessage } from "@copilot/client";
import { Badge, Card, Empty, ErrorBox, GitHubConnect, RelTime, Skeleton, StatusBadge, t, useGitHubSettings, useGitHubStatus, useWorkspaceId } from "@copilot/ui";
import { SettingsGitHubAppRepo } from "./SettingsGitHubAppRepo";
import { SettingsGitHubTokenRepo } from "./SettingsGitHubTokenRepo";
import { useProjectCan } from "./projectCan";

export function SettingsGitHubRepos() {
  const ws = useWorkspaceId();
  const can = useProjectCan();
  const settings = useGitHubSettings();
  const tokenMode = settings.data?.settings?.mode === "token";
  const repos = useQuery({ queryKey: ["task-github-repos", ws], queryFn: () => api.tasksGitHub.listTaskGitHubRepos({ workspaceId: ws }), enabled: !!ws });
  const rows = repos.data?.repos ?? [];
  return (
    <Card title={t("Repo GitHub của project")}>
      {!tokenMode && <AppAccount />}
      <ErrorBox error={repos.error ? errorMessage(repos.error) : null} />
      {repos.isLoading ? <Skeleton rows={3} /> : rows.length === 0 ? <Empty>{t("Chưa gắn repo nào.")}</Empty> : (
        <div className="space-y-2">
          {rows.map((r) => (
            <div key={r.id} className="flex flex-wrap items-center gap-2 rounded-md border border-line p-3 text-sm">
              <span className="mono break-all font-medium">{r.owner}/{r.name}</span>
              {r.installationId > 0n && <span className="text-xs text-fg-muted">{t("installation {id}", { id: r.installationId.toString() })}</span>}
              {r.allowedMethods.map((m) => <Badge key={m}>{m}</Badge>)}
              <span className="flex items-center gap-2 text-xs text-fg-subtle sm:ml-auto">
                {r.lastStatus && <StatusBadge status={r.lastStatus === "succeeded" ? "ok" : "failed"} />}
                {r.lastSyncedAt ? <>{t("Đối soát")} <RelTime at={r.lastSyncedAt} /></> : t("Chưa đối soát")}
              </span>
              {r.lastError && <div className="w-full text-xs text-danger">{r.lastError}</div>}
            </div>
          ))}
        </div>
      )}
      {can("tasks.admin") && (tokenMode ? <SettingsGitHubTokenRepo /> : <SettingsGitHubAppRepo />)}
    </Card>
  );
}

function AppAccount() {
  const status = useGitHubStatus();
  const s = status.data;
  if (status.isLoading) return <Skeleton rows={1} />;
  return (
    <div className="mb-3 space-y-2 text-sm">
      <ErrorBox error={status.error ? errorMessage(status.error) : null} />
      {s && !s.configured && <div className="text-xs text-fg-muted">{t("Project chưa có GitHub App. Nhập App ở mục GitHub App của project, hoặc chọn Personal access token.")}</div>}
      {s?.configured && (
        <div className="flex flex-wrap items-center gap-2">
          <span className="text-fg-muted">{t("Tài khoản GitHub của bạn")}</span>
          {s.userLogin ? <Badge tone="emerald">@{s.userLogin}</Badge> : <GitHubConnect />}
        </div>
      )}
    </div>
  );
}
