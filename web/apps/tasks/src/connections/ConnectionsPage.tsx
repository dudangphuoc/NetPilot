import { ErrorBox, PageHeader, t, useSession } from "@copilot/ui";
import { isIntegrationsAdmin } from "../features";
import { JiraConnections } from "./JiraConnections";
import { GitHubConnections } from "./GitHubConnections";
import { McpConnections } from "./McpConnections";

export function ConnectionsPage() {
  const { me } = useSession();
  return (
    <div className="page">
      <div className="page-body">
        <PageHeader title={t("Kết nối")}>{t("Jira, GitHub và MCP dùng chung cho mọi project; project chỉ chọn kết nối.")}</PageHeader>
        {isIntegrationsAdmin(me) ? <>
          <JiraConnections />
          <GitHubConnections />
          <McpConnections />
        </> : <ErrorBox error={t("Chỉ quản trị hệ thống hoặc quản trị tích hợp mới làm được việc này.")} />}
      </div>
    </div>
  );
}
