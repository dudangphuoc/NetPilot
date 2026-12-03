import type { ReactNode } from "react";
import { Link } from "@tanstack/react-router";
import { cx, PageHeader, t } from "@copilot/ui";
import { isProjectAdmin, settingsLabels, settingsSections, type SettingsSection } from "./features";
import { useProject } from "./ProjectScope";
import { ProjectSettingsGeneral } from "./ProjectSettingsGeneral";
import { ProjectSettingsAccess } from "./ProjectSettingsAccess";
import { ProjectSettingsFields } from "./ProjectSettingsFields";
import { ProjectSettingsWorkflows } from "./ProjectSettingsWorkflows";
import { ProjectSettingsIntegrations } from "./ProjectSettingsIntegrations";
import { ProjectSettingsAi } from "./ProjectSettingsAi";
import { ProjectSettingsBot } from "./ProjectSettingsBot";
import { ProjectSettingsKnowledge } from "./ProjectSettingsKnowledge";
import { ProjectSettingsMcp } from "./ProjectSettingsMcp";

const bodies: Record<SettingsSection, () => ReactNode> = {
  general: () => <ProjectSettingsGeneral />,
  access: () => <ProjectSettingsAccess />,
  fields: () => <ProjectSettingsFields />,
  workflows: () => <ProjectSettingsWorkflows />,
  integrations: () => <ProjectSettingsIntegrations />,
  ai: () => <ProjectSettingsAi />,
  bot: () => <ProjectSettingsBot />,
  knowledge: () => <ProjectSettingsKnowledge />,
  mcp: () => <ProjectSettingsMcp />,
};

export function ProjectSettings({ section }: { section: string }) {
  const project = useProject();
  const current = (settingsSections as readonly string[]).includes(section) ? section as SettingsSection : "general";
  if (!isProjectAdmin(project.myRole)) {
    return (
      <div className="grid flex-1 place-items-center p-6">
        <div className="max-w-md rounded-xl border border-line bg-surface p-6 text-center text-sm text-fg-muted">{t("Chỉ quản trị hoặc chủ sở hữu project mở được Cài đặt.")}</div>
      </div>
    );
  }
  return (
    <div className="min-h-0 flex-1 overflow-y-auto p-4">
      <div className="mx-auto max-w-5xl">
        <PageHeader title={t("Cài đặt project")}>{project.name}</PageHeader>
        <div className="flex flex-col gap-4 md:flex-row">
          <nav className="flex shrink-0 gap-1 overflow-x-auto md:w-48 md:flex-col">
            {settingsSections.map((s) => (
              <Link key={s} to="/p/$projectId/settings/$section" params={{ projectId: project.id, section: s }}
                className={cx("whitespace-nowrap rounded-md px-2 py-1.5 text-sm hover:bg-surface-2", s === current ? "bg-surface-2 text-fg" : "text-fg-muted")}>
                {t(settingsLabels[s])}
              </Link>
            ))}
          </nav>
          <div className="min-w-0 flex-1 space-y-4">{bodies[current]()}</div>
        </div>
      </div>
    </div>
  );
}
