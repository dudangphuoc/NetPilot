import { useState } from "react";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { api, errorMessage, type ProjectGitHub } from "@copilot/client";
import { Badge, Card, Empty, ErrorBox, Field, GitHubConnect, RelTime, Skeleton, StatusBadge, t, useGitHubStatus } from "@copilot/ui";
import { useProject } from "./ProjectScope";
import { splitRepo, useSaveRepo } from "./settingsRepo";
import { ProjectDefaultRepo } from "./ProjectDefaultRepo";

export function ProjectSettingsGitHub() {
  const project = useProject();
  const status = useGitHubStatus(project.id);
  const bound = status.data?.globalConnectionId ? status.data : undefined;
  return <>
    <Binding />
    <ProjectDefaultRepo />
    {bound && <Repos github={bound} />}
  </>;
}

function Binding() {
  const project = useProject();
  const queries = useQueryClient();
  const status = useGitHubStatus(project.id);
  const globals = useQuery({ queryKey: ["global-github"], queryFn: () => api.tasksGitHub.listGlobalGitHubConnections({}) });
  const [picked, setPicked] = useState<string | null>(null);
  const current = picked ?? status.data?.globalConnectionId ?? "";
  const save = useMutation({
    mutationFn: () => api.tasksGitHub.setProjectGitHub({ projectId: project.id, globalConnectionId: current }),
    onSuccess: () => { setPicked(null); void queries.invalidateQueries({ queryKey: ["task-github-status"] }); },
  });
  const rows = globals.data?.connections ?? [];
  const error = status.error ?? globals.error ?? save.error;
  return (
    <Card title={t("Kết nối GitHub")}>
      <ErrorBox error={error ? errorMessage(error) : null} />
      {status.isLoading || globals.isLoading ? <Skeleton rows={2} /> : rows.length === 0
        ? <Empty>{t("Chưa có kết nối GitHub chung. Nhờ quản trị tích hợp thêm ở Cài đặt chung › Kết nối.")}</Empty> : (
          <form className="grid gap-2 text-sm sm:grid-cols-[minmax(0,1fr)_auto]" onSubmit={(e) => { e.preventDefault(); save.mutate(); }}>
            <select className="input" value={current} onChange={(e) => setPicked(e.target.value)} aria-label={t("Kết nối")}>
              <option value="">{t("Chưa chọn")}</option>
              {rows.map((g) => <option key={g.id} value={g.id}>{g.name} · {g.kind === "app" ? "GitHub App" : "Token"}</option>)}
            </select>
            <button className="btn-primary" disabled={!current || current === status.data?.globalConnectionId || save.isPending}>{t("Lưu")}</button>
          </form>
        )}
    </Card>
  );
}

function Repos({ github }: { github: ProjectGitHub }) {
  const { workspaceId } = useProject();
  const repos = useQuery({ queryKey: ["task-github-repos", workspaceId], queryFn: () => api.tasksGitHub.listTaskGitHubRepos({ workspaceId }) });
  const rows = repos.data?.repos ?? [];
  const app = github.kind === "app";
  return (
    <Card title={t("Repo")} actions={app && (github.userLogin ? <Badge tone="emerald">@{github.userLogin}</Badge> : <GitHubConnect workspaceId={workspaceId} />)}>
      <div className="flex flex-col gap-3">
        <ErrorBox error={repos.error ? errorMessage(repos.error) : null} />
        {repos.isLoading ? <Skeleton rows={3} /> : rows.length === 0 ? <Empty>{t("Chưa gắn repo nào.")}</Empty> : (
          <div className="divide-y divide-line">
            {rows.map((r) => (
              <div key={r.id} className="flex flex-wrap items-center gap-2 py-2 text-sm">
                <span className="mono break-all font-medium">{r.owner}/{r.name}</span>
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
        <AddRepo app={app} connected={!!github.userLogin} />
      </div>
    </Card>
  );
}

function AddRepo({ app, connected }: { app: boolean; connected: boolean }) {
  const { workspaceId } = useProject();
  const found = useQuery({
    queryKey: ["task-github-installations", workspaceId],
    queryFn: () => api.tasksGitHub.listTaskGitHubInstallations({ workspaceId }),
    enabled: app && connected,
  });
  const [installation, setInstallation] = useState("");
  const [repo, setRepo] = useState("");
  const save = useSaveRepo(() => setRepo(""));
  const parsed = splitRepo(repo);
  const valid = !!parsed && (!app || /^\d+$/.test(installation));
  const installations = found.data?.installations ?? [];
  return (
    <form className="flex flex-col gap-2 text-sm"
      onSubmit={(e) => { e.preventDefault(); if (valid && parsed) save.mutate({ installation: app ? BigInt(installation) : 0n, ...parsed }); }}>
      <ErrorBox error={save.error ? errorMessage(save.error) : found.error ? errorMessage(found.error) : null} />
      <div className={app ? "grid gap-2 sm:grid-cols-[minmax(0,1fr)_minmax(0,1fr)_auto]" : "grid gap-2 sm:grid-cols-[minmax(0,1fr)_auto]"}>
        {app && (
          <Field label={t("Installation")}>
            <select className="input" value={installation} onChange={(e) => setInstallation(e.target.value)} disabled={!connected}>
              <option value="">{found.isLoading ? t("Đang tải…") : t("Chọn installation")}</option>
              {installations.map((i) => <option key={i.id.toString()} value={i.id.toString()}>{i.account} · {i.id.toString()}</option>)}
            </select>
          </Field>
        )}
        <Field label="owner/repo"><input className="input mono" placeholder="owner/repo" value={repo} onChange={(e) => setRepo(e.target.value)} /></Field>
        <button className="btn-primary self-end" disabled={!valid || save.isPending || (app && !connected)}>{t("Gắn repo")}</button>
      </div>
    </form>
  );
}
