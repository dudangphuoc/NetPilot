import { SettingsJiraConnections } from "./SettingsJiraConnections";
import { SettingsGitHubMode } from "./SettingsGitHubMode";
import { SettingsGitHubApp } from "./SettingsGitHubApp";
import { SettingsGitHubRepos } from "./SettingsGitHubRepos";
import { SettingsWebhookGuide } from "./SettingsWebhookGuide";

export function ProjectSettingsIntegrations() {
  return <>
    <SettingsJiraConnections />
    <SettingsGitHubMode />
    <SettingsGitHubApp />
    <SettingsGitHubRepos />
    <SettingsWebhookGuide />
  </>;
}
