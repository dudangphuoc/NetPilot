import { ExternalLink, Settings } from "lucide-react";
import { Card, PageHeader, t } from "@copilot/ui";
import { TasksGitHub } from "./TasksGitHub";

export function Tasks() {
  return (
    <>
      <PageHeader title={t("Task")} actions={<a className="btn-ghost" href="/tasks/" target="_blank" rel="noopener noreferrer"><ExternalLink size={14} />{t("Mở trang Task")}</a>}>
        {t("Quản lý task bật sẵn cho mọi workspace. Trang này chỉ giữ GitHub App của máy chủ.")}
      </PageHeader>
      <Card title={t("Tính năng, Jira, GitHub và repo")}>
        <div className="flex flex-wrap items-center justify-between gap-3 text-sm">
          <span className="text-fg-muted">{t("Quản trị task của workspace bật hoặc tắt từng tính năng, cấu hình kết nối Jira, chính sách xung đột, cách kết nối GitHub và gắn repo ở trang Task.")}</span>
          <a className="btn-ghost" href="/tasks/settings" target="_blank" rel="noopener noreferrer"><Settings size={14} />{t("Mở Cài đặt ở trang Task")}</a>
        </div>
      </Card>
      <TasksGitHub />
    </>
  );
}
