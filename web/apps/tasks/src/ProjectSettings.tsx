import type { ReactNode } from "react";
import { ErrorBox, PageHeader, t } from "@copilot/ui";
import { isProjectAdmin, settingsLabels, settingsSections, type SettingsSection } from "./features";
import { useProject } from "./ProjectScope";
import { ProjectSettingsGeneral } from "./ProjectSettingsGeneral";
import { ProjectSettingsMembers } from "./ProjectSettingsMembers";
import { ProjectSettingsFields } from "./ProjectSettingsFields";
import { ProjectSettingsWorkflows } from "./ProjectSettingsWorkflows";
import { ProjectSettingsJira } from "./ProjectSettingsJira";
import { ProjectSettingsGitHub } from "./ProjectSettingsGitHub";
import { ProjectSettingsAi } from "./ProjectSettingsAi";
import { ProjectSettingsBot } from "./ProjectSettingsBot";
import { ProjectSettingsKnowledge } from "./ProjectSettingsKnowledge";
import { ProjectSettingsMcp } from "./ProjectSettingsMcp";

const bodies: Record<SettingsSection, () => ReactNode> = {
  general: () => <ProjectSettingsGeneral />,
  members: () => <ProjectSettingsMembers />,
  fields: () => <ProjectSettingsFields />,
  workflows: () => <ProjectSettingsWorkflows />,
  jira: () => <ProjectSettingsJira />,
  github: () => <ProjectSettingsGitHub />,
  ai: () => <ProjectSettingsAi />,
  bot: () => <ProjectSettingsBot />,
  knowledge: () => <ProjectSettingsKnowledge />,
  mcp: () => <ProjectSettingsMcp />,
};

export function ProjectSettings({ section }: { section: string }) {
  const project = useProject();
  const current = (settingsSections as readonly string[]).includes(section) ? section as SettingsSection : "general";
  return (
    <div className="min-h-0 flex-1 overflow-y-auto p-4">
      <div className="flex flex-col gap-4">
        <PageHeader title={t(settingsLabels[current])}>{project.name}</PageHeader>
        {isProjectAdmin(project.myRole) ? bodies[current]() : <ErrorBox error={t("Chỉ quản trị hoặc chủ sở hữu project mở được Cài đặt.")} />}
      </div>
    </div>
  );
}
