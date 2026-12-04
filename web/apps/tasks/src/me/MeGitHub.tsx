import { useQueries, useQuery } from "@tanstack/react-query";
import { api, errorMessage, type ProjectGitHub } from "@copilot/client";
import { Badge, Card, Empty, ErrorBox, GitHubConnect, Skeleton, t } from "@copilot/ui";

type Account = { connectionId: string; name: string; workspaceId: string; login: string; projects: string[] };

export function MeGitHub() {
  const projects = useQuery({ queryKey: ["task-projects"], queryFn: () => api.tasks.listTaskProjects({ workspaceId: "" }) });
  const list = (projects.data?.projects ?? []).filter((p) => !p.closedAt);
  const bindings = useQueries({
    queries: list.map((p) => ({
      queryKey: ["task-github-status", p.id],
      queryFn: async () => (await api.tasksGitHub.getProjectGitHub({ projectId: p.id })).github,
      staleTime: 30_000,
    })),
  });
  const accounts = new Map<string, Account>();
  list.forEach((p, i) => {
    const g: ProjectGitHub | undefined = bindings[i]?.data;
    if (!g?.globalConnectionId || g.kind !== "app") return;
    const a = accounts.get(g.globalConnectionId) ?? { connectionId: g.globalConnectionId, name: g.name, workspaceId: p.workspaceId, login: "", projects: [] };
    a.projects.push(p.key);
    if (g.userLogin) a.login = g.userLogin;
    accounts.set(g.globalConnectionId, a);
  });
  const rows = [...accounts.values()];
  const loading = projects.isLoading || bindings.some((b) => b.isLoading);
  return (
    <Card title={t("Tài khoản GitHub")}>
      <ErrorBox error={projects.error ? errorMessage(projects.error) : null} />
      {loading ? <Skeleton rows={2} /> : rows.length === 0 ? <Empty>{t("Chưa project nào của bạn dùng GitHub App.")}</Empty> : (
        <div className="divide-y divide-line">
          {rows.map((a) => (
            <div key={a.connectionId} className="flex flex-wrap items-center gap-2 py-2 text-sm">
              <span className="font-medium">{a.name}</span>
              <span className="min-w-0 flex-1 truncate text-xs text-fg-subtle">{a.projects.join(", ")}</span>
              {a.login ? <Badge tone="emerald">@{a.login}</Badge> : <GitHubConnect workspaceId={a.workspaceId} />}
            </div>
          ))}
        </div>
      )}
    </Card>
  );
}
