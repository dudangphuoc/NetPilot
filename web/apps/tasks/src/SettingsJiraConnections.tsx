import { useState } from "react";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { api, errorMessage, type JiraConnection } from "@copilot/client";
import { Badge, Card, Empty, ErrorBox, RelTime, Skeleton, StatusBadge, t, useWorkspaceId } from "@copilot/ui";
import { SettingsJiraForm } from "./SettingsJiraForm";
import { SettingsJiraRuns } from "./SettingsJiraRuns";
import { useProjectCan } from "./projectCan";

export function SettingsJiraConnections() {
  const ws = useWorkspaceId();
  const can = useProjectCan();
  const list = useQuery({ queryKey: ["jira-connections", ws], queryFn: () => api.tasksJira.listJiraConnections({ workspaceId: ws }), enabled: !!ws });
  const [editing, setEditing] = useState<JiraConnection | "new" | null>(null);
  const rows = list.data?.connections ?? [];
  return (
    <Card title={t("Kết nối Jira")}>
      <ErrorBox error={list.error ? errorMessage(list.error) : null} />
      {list.isLoading ? <Skeleton rows={3} /> : rows.length === 0 ? <Empty>{t("Chưa có kết nối Jira nào.")}</Empty> : (
        <div className="space-y-3">{rows.map((c) => <ConnectionRow key={c.id} connection={c} onEdit={() => setEditing(c)} />)}</div>
      )}
      {can("tasks.admin") && (editing ? (
        <SettingsJiraForm key={editing === "new" ? "new" : editing.id} connection={editing === "new" ? undefined : editing} onDone={() => setEditing(null)} />
      ) : (
        <div className="mt-4 flex justify-end"><button className="btn-primary" onClick={() => setEditing("new")}>{t("Thêm kết nối")}</button></div>
      ))}
    </Card>
  );
}

function ConnectionRow({ connection: c, onEdit }: { connection: JiraConnection; onEdit: () => void }) {
  const ws = useWorkspaceId();
  const can = useProjectCan();
  const queries = useQueryClient();
  const [showRuns, setShowRuns] = useState(false);
  const test = useMutation({ mutationFn: () => api.tasksJira.testJiraConnection({ workspaceId: ws, id: c.id }) });
  const run = useMutation({
    mutationFn: () => api.tasksJira.runJiraImport({ workspaceId: ws, id: c.id }),
    onSuccess: () => { setShowRuns(true); void queries.invalidateQueries({ queryKey: ["jira-connections", ws] }); void queries.invalidateQueries({ queryKey: ["jira-runs", ws, c.id] }); },
  });
  const hook = `${location.origin}/hooks/jira/${c.id}`;
  return (
    <div className="rounded-md border border-line p-3 text-sm">
      <div className="flex flex-wrap items-center gap-2">
        <span className="font-medium">{c.name}</span>
        <StatusBadge status={c.enabled ? "ok" : "cancelled"} />
        <span className="mono break-all text-xs text-fg-muted">{c.baseUrl}</span>
        <span className="text-xs text-fg-muted">{c.authEmail}</span>
        <span className="flex flex-wrap gap-2 sm:ml-auto">
          {can("tasks.admin") && <button className="btn-ghost" onClick={onEdit}>{t("Sửa")}</button>}
          {can("tasks.admin") && <button className="btn-ghost" disabled={test.isPending} onClick={() => test.mutate()}>{t("Thử kết nối")}</button>}
          {can("tasks.write") && <button className="btn-ghost" disabled={run.isPending} onClick={() => run.mutate()}>{t("Chạy nhập ngay")}</button>}
          <button className="btn-ghost" onClick={() => setShowRuns(!showRuns)}>{showRuns ? t("Ẩn lần đồng bộ") : t("Lần đồng bộ")}</button>
        </span>
      </div>
      <div className="mt-1 grid gap-1 text-xs text-fg-muted sm:grid-cols-2">
        <div className="break-words"><span className="text-fg-subtle">JQL</span> <span className="mono">{c.jql}</span></div>
        <div><span className="text-fg-subtle">{t("Lịch")}</span> <span className="mono">{c.cron}</span> ({c.timezone}){c.nextRunAt && <> · {t("lần tới")} <RelTime at={c.nextRunAt} /></>}</div>
        <div><span className="text-fg-subtle">{t("Story point")}</span> <span className="mono">{c.storyPointField || "—"}</span> · <span className="text-fg-subtle">{t("Loại issue")}</span> {c.issueType}</div>
        <div><span className="text-fg-subtle">{t("Đã nhập tới")}</span> {c.cursor ? <RelTime at={c.cursor} /> : "—"}</div>
      </div>
      <div className="mt-2 flex flex-wrap items-center gap-2 text-xs">
        <span className="text-fg-subtle">{t("Webhook URL")}</span>
        <code className="mono select-all break-all">{hook}</code>
        <button className="btn-ghost px-2 py-0.5" onClick={() => void navigator.clipboard.writeText(hook)}>{t("Chép")}</button>
        {c.hasWebhookSecret ? <Badge tone="emerald">{t("Đã có webhook secret")}</Badge> : <Badge>{t("Chưa có webhook secret")}</Badge>}
      </div>
      <ErrorBox error={test.error ? errorMessage(test.error) : run.error ? errorMessage(run.error) : null} />
      {test.data && <div className="mt-1 text-xs text-success">{t("Kết nối được, tài khoản dịch vụ: {name}", { name: test.data.accountName })}</div>}
      {run.isSuccess && <div className="mt-1 text-xs text-fg-muted">{t("Đã xếp lượt nhập; worker chạy trong ít phút.")}</div>}
      {showRuns && <SettingsJiraRuns connectionId={c.id} />}
    </div>
  );
}
