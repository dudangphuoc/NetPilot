import { useState } from "react";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { api, errorMessage, type GlobalJiraConnection, type ProjectJira } from "@copilot/client";
import { Card, Empty, ErrorBox, Field, Skeleton, t } from "@copilot/ui";
import { useProject } from "./ProjectScope";
import { useProjectCan } from "./projectCan";
import { SettingsJiraRuns } from "./SettingsJiraRuns";
import { JiraPullKeys } from "./connections/JiraBind";
import { JiraScopeField, jiraScopeOf, type JiraSyncScope } from "./connections/JiraScope";
import { JiraCleanup } from "./connections/JiraCleanup";

export function ProjectSettingsJira() {
  const project = useProject();
  const jira = useQuery({ queryKey: ["project-jira", project.id], queryFn: async () => (await api.tasksJira.getProjectJira({ projectId: project.id })).jira });
  const globals = useQuery({ queryKey: ["global-jira"], queryFn: () => api.tasksJira.listGlobalJiraConnections({}) });
  const can = useProjectCan();
  const error = jira.error ?? globals.error;
  return <>
    <Card title={t("Kết nối Jira")}>
      <ErrorBox error={error ? errorMessage(error) : null} />
      {jira.isLoading || globals.isLoading ? <Skeleton rows={4} /> : (globals.data?.connections.length ?? 0) === 0
        ? <Empty>{t("Chưa có kết nối Jira chung. Nhờ quản trị tích hợp thêm ở Cài đặt chung › Kết nối.")}</Empty>
        : <JiraForm key={jira.data?.connectionId ?? "new"} saved={jira.data} globals={globals.data?.connections ?? []} />}
    </Card>
    {jira.data?.connectionId && <JiraRuns connectionId={jira.data.connectionId} whole={jira.data.syncScope === "all"} />}
    {jira.data?.connectionId && jira.data.syncScope === "selected" && can("tasks.admin") && <JiraCleanup projectId={project.id} />}
  </>;
}

function JiraForm({ saved, globals }: { saved?: ProjectJira; globals: GlobalJiraConnection[] }) {
  const project = useProject();
  const queries = useQueryClient();
  const [f, setF] = useState({
    globalConnectionId: saved?.globalConnectionId || globals[0]?.id || "", jiraProjectKey: saved?.jiraProjectKey ?? "", jql: saved?.jql ?? "",
    issueType: saved?.issueType || "Task", storyPointField: saved?.storyPointField ?? "", cron: saved?.cron ?? "", timezone: saved?.timezone || "Asia/Ho_Chi_Minh",
    enabled: saved?.enabled ?? true,
  });
  const [scope, setScope] = useState<JiraSyncScope>(jiraScopeOf(saved?.syncScope));
  const set = (k: keyof typeof f) => (e: React.ChangeEvent<HTMLInputElement | HTMLSelectElement>) => setF({ ...f, [k]: e.target.value });
  const save = useMutation({
    mutationFn: () => api.tasksJira.setProjectJira({
      projectId: project.id, globalConnectionId: f.globalConnectionId, jiraProjectKey: f.jiraProjectKey.trim(), jql: f.jql.trim(), issueType: f.issueType.trim(),
      storyPointField: f.storyPointField.trim(), cron: f.cron.trim(), timezone: f.timezone.trim(), enabled: f.enabled,
      syncScope: scope,
    }),
    onSuccess: () => void queries.invalidateQueries({ queryKey: ["project-jira", project.id] }),
  });
  return (
    <form className="flex flex-col gap-3 text-sm" onSubmit={(e) => { e.preventDefault(); save.mutate(); }}>
      <div className="form-grid">
        <Field label={t("Kết nối")}>
          <select className="input" value={f.globalConnectionId} onChange={set("globalConnectionId")}>
            {globals.map((g) => <option key={g.id} value={g.id}>{g.name} · {g.baseUrl}</option>)}
          </select>
        </Field>
        <Field label={t("Jira project key")}><input className="input mono" value={f.jiraProjectKey} onChange={set("jiraProjectKey")} placeholder="ABC" /></Field>
        <Field label="JQL"><input className="input mono" value={f.jql} onChange={set("jql")} placeholder={f.jiraProjectKey.trim() ? `project = "${f.jiraProjectKey.trim().toUpperCase()}"` : "project = ABC"} /></Field>
        <Field label={t("Loại issue")}><input className="input" value={f.issueType} onChange={set("issueType")} /></Field>
        <Field label={t("Trường story point")}><input className="input mono" value={f.storyPointField} onChange={set("storyPointField")} placeholder="customfield_10016" /></Field>
        <Field label={t("Lịch (cron, trống = 5 phút)")}><input className="input mono" value={f.cron} onChange={set("cron")} placeholder="*/5 * * * *" /></Field>
        <Field label={t("Múi giờ")}><input className="input mono" value={f.timezone} onChange={set("timezone")} /></Field>
        <JiraScopeField value={scope} onChange={setScope}
          source={{ globalConnectionId: f.globalConnectionId, projectId: project.id, jiraProjectKey: f.jiraProjectKey.trim(), jql: f.jql.trim() }} />
        <label className="flex items-center gap-2 self-end pb-2">
          <input type="checkbox" checked={f.enabled} onChange={(e) => setF({ ...f, enabled: e.target.checked })} />{t("Bật đồng bộ")}
        </label>
      </div>
      <ErrorBox error={save.error ? errorMessage(save.error) : null} />
      {save.isSuccess && <div className="text-xs text-success">{t("Đã lưu.")}</div>}
      <div className="flex justify-end"><button className="btn-primary" disabled={!f.globalConnectionId || !(f.jql.trim() || f.jiraProjectKey.trim()) || save.isPending}>{t("Lưu")}</button></div>
    </form>
  );
}

function JiraRuns({ connectionId, whole }: { connectionId: string; whole: boolean }) {
  const project = useProject();
  const can = useProjectCan();
  const queries = useQueryClient();
  const run = useMutation({
    mutationFn: () => api.tasksJira.runJiraImport({ workspaceId: project.workspaceId, id: connectionId }),
    onSuccess: () => void queries.invalidateQueries({ queryKey: ["jira-runs", project.workspaceId, connectionId] }),
  });
  return (
    <Card title={t("Lần đồng bộ")} actions={can("tasks.admin") && whole && <button className="btn-ghost" disabled={run.isPending} onClick={() => run.mutate()}>{t("Chạy đồng bộ toàn bộ ngay")}</button>}>
      <ErrorBox error={run.error ? errorMessage(run.error) : null} />
      {can("tasks.write") && <JiraPullKeys projectId={project.id} />}
      <SettingsJiraRuns connectionId={connectionId} />
    </Card>
  );
}
