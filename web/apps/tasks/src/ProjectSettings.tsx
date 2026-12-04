import type { ReactNode } from "react";
import { ErrorBox, PageHeader, t } from "@copilot/ui";
import { isProjectAdmin, settingsLabels, settingsSections, type SettingsSection } from "./features";
import { useProject } from "./ProjectScope";
import { ProjectSettingsAccess, ProjectSettingsDanger, ProjectSettingsGeneral } from "./ProjectSettingsGeneral";
import { ProjectSettingsMembers } from "./ProjectSettingsMembers";

const bodies: Record<SettingsSection, () => ReactNode> = {
  general: () => <ProjectSettingsGeneral />,
  members: () => <ProjectSettingsMembers />,
  access: () => <ProjectSettingsAccess />,
  danger: () => <ProjectSettingsDanger />,
};

export function ProjectSettings({ section }: { section: string }) {
  const project = useProject();
  const current = (settingsSections as readonly string[]).includes(section) ? section as SettingsSection : "general";
  return (
    <div className="page">
      <div className="page-body">
        <PageHeader title={t(settingsLabels[current])}>{project.name}</PageHeader>
        {isProjectAdmin(project.myRole) ? bodies[current]() : <ErrorBox error={t("Chỉ quản trị hoặc chủ sở hữu project mở được Cài đặt.")} />}
      </div>
    </div>
  );
}
