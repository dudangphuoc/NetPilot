import { PageHeader, t, useCan } from "@copilot/ui";
import { usePolicies } from "./features";
import { SettingsFeatureOff } from "./SettingsFeatureOff";
import { SettingsFeatures } from "./SettingsFeatures";
import { SettingsGitHubMode } from "./SettingsGitHubMode";
import { SettingsGitHubRepos } from "./SettingsGitHubRepos";
import { SettingsJiraConflict } from "./SettingsJiraConflict";
import { SettingsJiraConnections } from "./SettingsJiraConnections";
import { SettingsWebhookGuide } from "./SettingsWebhookGuide";

export function SettingsPage() {
  const can = useCan();
  const { query, on } = usePolicies();
  if (!can("tasks.admin")) {
    return (
      <div className="grid flex-1 place-items-center p-6">
        <div className="max-w-md rounded-xl border border-line bg-surface p-6 text-center text-sm text-fg-muted">{t("Chỉ quản trị task của workspace mở được trang Cài đặt.")}</div>
      </div>
    );
  }
  const jira = on("tasks-jira");
  const github = on("tasks-github");
  return (
    <div className="min-h-0 flex-1 overflow-y-auto p-4">
      <div className="mx-auto max-w-4xl">
        <PageHeader title={t("Cài đặt")}>{t("Bật hoặc tắt từng tính năng, kết nối Jira, GitHub và repo của workspace.")}</PageHeader>
        <div className="space-y-4">
          <SettingsFeatures />
          {jira ? <>
            <SettingsJiraConflict policy={query.data?.policies.find((p) => p.feature === "tasks-jira")} />
            <SettingsJiraConnections />
          </> : <SettingsFeatureOff title={t("Kết nối Jira")} name="Jira" />}
          {github ? <>
            <SettingsGitHubMode />
            <SettingsGitHubRepos />
          </> : <SettingsFeatureOff title={t("Repo GitHub của workspace")} name="GitHub" />}
          <SettingsWebhookGuide jira={jira} github={github} />
        </div>
      </div>
    </div>
  );
}
