import type { ReactNode } from "react";
import { useQuery } from "@tanstack/react-query";
import { useNavigate } from "@tanstack/react-router";
import { api, errorMessage } from "@copilot/client";
import { Card, Empty, ErrorBox, Field, PageHeader, Skeleton, t, useSession } from "@copilot/ui";
import { globalInstanceSections, globalLabels, globalSections, isIntegrationsAdmin, isProjectAdmin, type GlobalSection } from "./features";
import { ProjectScope } from "./ProjectScope";
import { GlobalSettingsAi } from "./GlobalSettingsAi";
import { JiraConnections } from "./connections/JiraConnections";
import { GitHubConnections } from "./connections/GitHubConnections";
import { McpConnections } from "./connections/McpConnections";
import { ProjectSettingsFields } from "./ProjectSettingsFields";
import { ProjectSettingsWorkflows } from "./ProjectSettingsWorkflows";
import { ProjectSettingsJira } from "./ProjectSettingsJira";
import { ProjectSettingsGitHub } from "./ProjectSettingsGitHub";
import { ProjectSettingsBot } from "./ProjectSettingsBot";
import { ProjectSettingsKnowledge } from "./ProjectSettingsKnowledge";
import { ProjectSettingsMcp } from "./ProjectSettingsMcp";

const bodies: Record<GlobalSection, () => ReactNode> = {
  ai: () => <GlobalSettingsAi />,
  connections: () => <><JiraConnections /><GitHubConnections /><McpConnections /></>,
  fields: () => <ProjectSettingsFields />,
  workflows: () => <ProjectSettingsWorkflows />,
  jira: () => <ProjectSettingsJira />,
  github: () => <ProjectSettingsGitHub />,
  bot: () => <ProjectSettingsBot />,
  knowledge: () => <ProjectSettingsKnowledge />,
  mcp: () => <ProjectSettingsMcp />,
};

export function GlobalSettings({ section, projectId }: { section: string; projectId?: string }) {
  const { me } = useSession();
  const current = (globalSections as readonly string[]).includes(section) ? section as GlobalSection : "ai";
  return (
    <div className="page">
      <div className="page-body">
        <PageHeader title={t(globalLabels[current])}>{t("Cài đặt chung")}</PageHeader>
        {!isIntegrationsAdmin(me) ? <ErrorBox error={t("Chỉ quản trị hệ thống hoặc quản trị tích hợp mới làm được việc này.")} />
          : globalInstanceSections.includes(current) ? bodies[current]() : <ProjectBound section={current} projectId={projectId} />}
      </div>
    </div>
  );
}

function ProjectBound({ section, projectId }: { section: GlobalSection; projectId?: string }) {
  const navigate = useNavigate();
  const list = useQuery({ queryKey: ["task-projects"], queryFn: () => api.tasks.listTaskProjects({ workspaceId: "" }) });
  const rows = (list.data?.projects ?? []).filter((p) => isProjectAdmin(p.myRole) && !p.closedAt);
  const picked = rows.find((p) => p.id === projectId)?.id ?? rows[0]?.id ?? "";
  const pick = (id: string) => void navigate({ to: "/settings/$section", params: { section }, search: { project: id } });
  return <>
    <Card title={t("Project")}>
      <ErrorBox error={list.error ? errorMessage(list.error) : null} />
      {list.isLoading ? <Skeleton rows={1} /> : rows.length === 0 ? <Empty>{section === "jira" ? t("Bạn chưa quản trị project nào. Thêm kết nối Jira bên dưới rồi bấm “Gắn project” để tạo project từ Jira.") : t("Bạn chưa quản trị project nào.")}</Empty> : (
        <Field label={t("Áp dụng cho project")}>
          <select className="input w-auto max-w-xs" value={picked} onChange={(e) => pick(e.target.value)}>
            {rows.map((p) => <option key={p.id} value={p.id}>{p.key} · {p.name}</option>)}
          </select>
        </Field>
      )}
    </Card>
    {!picked && section === "jira" && <JiraConnections />}
    {picked && <ProjectScope key={picked} projectId={picked}>{bodies[section]()}</ProjectScope>}
  </>;
}
