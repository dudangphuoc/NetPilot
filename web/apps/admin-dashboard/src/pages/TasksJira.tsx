import { useState } from "react";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { api, errorMessage, errorReason, type JiraConnection, type TaskFeaturePolicy } from "@copilot/client";
import { Badge, Card, Empty, ErrorBox, Field, RelTime, Skeleton, StatusBadge, t, useCan, useWorkspaceId } from "@copilot/ui";

const CONFLICT_POLICIES = ["manual", "jira_wins", "copilot_wins"] as const;

function conflictLabel(policy: string): string {
  return policy === "jira_wins" ? t("Jira thắng") : policy === "copilot_wins" ? t("Copilot thắng") : t("Thủ công (người dùng chọn trong task)");
}

function saveError(e: unknown): string {
  return errorReason(e) === "TASKS_JIRA_SITE_CHANGE_HAS_LINKS"
    ? t("Kết nối này đã liên kết issue của site cũ (hoặc đang đồng bộ) nên không đổi được địa chỉ Jira. Hãy tạo kết nối mới cho site khác.")
    : errorMessage(e);
}

function readSettings(json: string): Record<string, unknown> {
  try {
    const parsed: unknown = JSON.parse(json || "{}");
    return parsed && typeof parsed === "object" && !Array.isArray(parsed) ? parsed as Record<string, unknown> : {};
  } catch {
    return {};
  }
}

function RunStatus({ status }: { status: string }) {
  if (status === "succeeded") return <Badge tone="emerald">{t("Thành công")}</Badge>;
  if (status === "running") return <Badge tone="sky">{t("Đang chạy")}</Badge>;
  if (status === "partial") return <Badge tone="amber">{t("Một phần")}</Badge>;
  return <Badge tone="rose">{t("Thất bại")}</Badge>;
}

export function TasksJira({ policy, enabled }: { policy?: TaskFeaturePolicy; enabled: boolean }) {
  return (
    <>
      <ConflictPolicy policy={policy} />
      <Card title={t("Kết nối Jira")} className="mt-4">
        {enabled ? <Connections /> : <Empty>{t("Bật tính năng Jira ở trên để thêm kết nối.")}</Empty>}
      </Card>
    </>
  );
}

function ConflictPolicy({ policy }: { policy?: TaskFeaturePolicy }) {
  const ws = useWorkspaceId();
  const can = useCan();
  const queries = useQueryClient();
  const settings = readSettings(policy?.settingsJson ?? "");
  const current = typeof settings.conflict === "string" && (CONFLICT_POLICIES as readonly string[]).includes(settings.conflict) ? settings.conflict : "manual";
  const save = useMutation({
    mutationFn: (conflict: string) => api.tasks.setTaskPolicy({
      workspaceId: ws, feature: "tasks-jira", enabled: !!policy?.enabled, settingsJson: JSON.stringify({ ...settings, conflict }),
    }),
    onSettled: () => queries.invalidateQueries({ queryKey: ["task-policies", ws] }),
  });
  return (
    <Card title={t("Chính sách xung đột Jira")} className="mt-4">
      <p className="mb-2 text-xs text-fg-muted">{t("Khi cùng một trường bị sửa ở cả Copilot và Jira giữa hai lần đồng bộ.")}</p>
      <ErrorBox error={save.error ? errorMessage(save.error) : null} />
      <div className="flex flex-wrap gap-3">
        {CONFLICT_POLICIES.map((p) => (
          <label key={p} className="flex items-center gap-2 text-sm">
            <input type="radio" name="jira-conflict" checked={current === p} disabled={!policy || !can("tasks.admin") || save.isPending} onChange={() => save.mutate(p)} />
            {conflictLabel(p)}
          </label>
        ))}
      </div>
    </Card>
  );
}

function Connections() {
  const ws = useWorkspaceId();
  const can = useCan();
  const list = useQuery({ queryKey: ["jira-connections", ws], queryFn: () => api.tasksJira.listJiraConnections({ workspaceId: ws }), enabled: !!ws });
  const [editing, setEditing] = useState<JiraConnection | "new" | null>(null);
  const rows = list.data?.connections ?? [];
  return (
    <>
      <ErrorBox error={list.error ? errorMessage(list.error) : null} />
      {list.isLoading ? <Skeleton rows={3} /> : rows.length === 0 ? <Empty>{t("Chưa có kết nối Jira nào.")}</Empty> : (
        <div className="space-y-3">{rows.map((c) => <ConnectionRow key={c.id} connection={c} onEdit={() => setEditing(c)} />)}</div>
      )}
      {can("tasks.admin") && (editing ? (
        <ConnectionForm key={editing === "new" ? "new" : editing.id} connection={editing === "new" ? undefined : editing} onDone={() => setEditing(null)} />
      ) : (
        <div className="mt-4 flex justify-end"><button className="btn-primary" onClick={() => setEditing("new")}>{t("Thêm kết nối")}</button></div>
      ))}
      <WebhookGuide />
    </>
  );
}

function ConnectionRow({ connection: c, onEdit }: { connection: JiraConnection; onEdit: () => void }) {
  const ws = useWorkspaceId();
  const can = useCan();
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
        <span className="mono text-xs text-fg-muted">{c.baseUrl}</span>
        <span className="text-xs text-fg-muted">{c.authEmail}</span>
        <span className="ml-auto flex flex-wrap gap-2">
          {can("tasks.admin") && <button className="btn-ghost" onClick={onEdit}>{t("Sửa")}</button>}
          {can("tasks.admin") && <button className="btn-ghost" disabled={test.isPending} onClick={() => test.mutate()}>{t("Thử kết nối")}</button>}
          {can("tasks.write") && <button className="btn-ghost" disabled={run.isPending} onClick={() => run.mutate()}>{t("Chạy nhập ngay")}</button>}
          <button className="btn-ghost" onClick={() => setShowRuns(!showRuns)}>{showRuns ? t("Ẩn lần đồng bộ") : t("Lần đồng bộ")}</button>
        </span>
      </div>
      <div className="mt-1 grid gap-1 text-xs text-fg-muted sm:grid-cols-2">
        <div><span className="text-fg-subtle">JQL</span> <span className="mono">{c.jql}</span></div>
        <div><span className="text-fg-subtle">{t("Lịch")}</span> <span className="mono">{c.cron}</span> ({c.timezone}){c.nextRunAt && <> · {t("lần tới")} <RelTime at={c.nextRunAt} /></>}</div>
        <div><span className="text-fg-subtle">{t("Story point")}</span> <span className="mono">{c.storyPointField || "—"}</span> · <span className="text-fg-subtle">{t("Loại issue")}</span> {c.issueType}</div>
        <div><span className="text-fg-subtle">{t("Đã nhập tới")}</span> {c.cursor ? <RelTime at={c.cursor} /> : "—"}</div>
      </div>
      <div className="mt-2 flex flex-wrap items-center gap-2 text-xs">
        <span className="text-fg-subtle">{t("Webhook URL")}</span>
        <code className="mono select-all">{hook}</code>
        <button className="btn-ghost px-2 py-0.5" onClick={() => void navigator.clipboard.writeText(hook)}>{t("Chép")}</button>
        {c.hasWebhookSecret ? <Badge tone="emerald">{t("Đã có webhook secret")}</Badge> : <Badge>{t("Chưa có webhook secret")}</Badge>}
      </div>
      <ErrorBox error={test.error ? errorMessage(test.error) : run.error ? errorMessage(run.error) : null} />
      {test.data && <div className="mt-1 text-xs text-success">{t("Kết nối được, tài khoản dịch vụ: {name}", { name: test.data.accountName })}</div>}
      {run.isSuccess && <div className="mt-1 text-xs text-fg-muted">{t("Đã xếp lượt nhập; worker chạy trong ít phút.")}</div>}
      {showRuns && <Runs connectionId={c.id} />}
    </div>
  );
}

function Runs({ connectionId }: { connectionId: string }) {
  const ws = useWorkspaceId();
  const runs = useQuery({
    queryKey: ["jira-runs", ws, connectionId],
    queryFn: () => api.tasksJira.listJiraSyncRuns({ workspaceId: ws, connectionId, limit: 20 }),
    refetchInterval: (q) => q.state.data?.runs.some((r) => r.status === "running") ? 3000 : false,
  });
  const rows = runs.data?.runs ?? [];
  return (
    <div className="mt-3 border-t border-line pt-2">
      <ErrorBox error={runs.error ? errorMessage(runs.error) : null} />
      {runs.isLoading ? <Skeleton rows={2} /> : rows.length === 0 ? <div className="text-xs text-fg-subtle">{t("Chưa có lần đồng bộ nào.")}</div> : (
        <table className="w-full text-xs">
          <thead className="text-fg-subtle">
            <tr><th className="py-1 text-left">{t("Bắt đầu")}</th><th className="text-left">{t("Nguồn")}</th><th className="text-left">{t("Trạng thái")}</th>
              <th className="text-right">{t("Tạo")}</th><th className="text-right">{t("Sửa")}</th><th className="text-right">{t("Không đổi")}</th><th className="text-right">{t("Lỗi")}</th></tr>
          </thead>
          <tbody>
            {rows.map((r) => (
              <tr key={r.id} className="border-t border-line align-top">
                <td className="py-1"><RelTime at={r.startedAt} /></td>
                <td>{r.trigger === "manual" ? t("Tay") : t("Lịch")}</td>
                <td><RunStatus status={r.status} />{r.error && <div className="text-danger">{r.error}</div>}</td>
                <td className="text-right mono">{r.created}</td><td className="text-right mono">{r.updated}</td>
                <td className="text-right mono">{r.unchanged}</td><td className="text-right mono">{r.failed}</td>
              </tr>
            ))}
          </tbody>
        </table>
      )}
    </div>
  );
}

function ConnectionForm({ connection, onDone }: { connection?: JiraConnection; onDone: () => void }) {
  const ws = useWorkspaceId();
  const queries = useQueryClient();
  const [form, setForm] = useState({
    name: connection?.name ?? "", baseUrl: connection?.baseUrl ?? "", authEmail: connection?.authEmail ?? "", apiToken: "", jql: connection?.jql ?? "",
    storyPointField: connection?.storyPointField ?? "", issueType: connection?.issueType ?? "Task", cron: connection?.cron ?? "", timezone: connection?.timezone ?? "UTC",
    enabled: connection?.enabled ?? true, webhookSecret: "",
  });
  const set = (k: keyof typeof form) => (e: { target: { value: string } }) => setForm({ ...form, [k]: e.target.value });
  const save = useMutation({
    mutationFn: () => api.tasksJira.saveJiraConnection({ workspaceId: ws, id: connection?.id ?? "", ...form }),
    onSuccess: () => { void queries.invalidateQueries({ queryKey: ["jira-connections", ws] }); onDone(); },
  });
  return (
    <form className="mt-4 space-y-3 border-t border-line pt-4" autoComplete="off" onSubmit={(e) => { e.preventDefault(); save.mutate(); }}>
      <div className="font-medium">{connection ? t("Sửa kết nối {name}", { name: connection.name }) : t("Kết nối Jira mới")}</div>
      <ErrorBox error={save.error ? saveError(save.error) : null} />
      <div className="grid gap-3 sm:grid-cols-2">
        <Field label={t("Tên")}><input className="input" value={form.name} onChange={set("name")} /></Field>
        <Field label={t("Địa chỉ Jira (https://<site>.atlassian.net)")}><input className="input mono" value={form.baseUrl} onChange={set("baseUrl")} placeholder="https://example.atlassian.net" /></Field>
        <Field label={t("Email tài khoản dịch vụ")}><input className="input" type="email" value={form.authEmail} onChange={set("authEmail")} /></Field>
        <Field label={connection ? t("API token (để trống: giữ token đã lưu)") : t("API token")}>
          <input className="input mono" type="password" value={form.apiToken} onChange={set("apiToken")} autoComplete="new-password" />
        </Field>
      </div>
      <Field label={t("JQL (không có ORDER BY)")}><textarea className="input mono min-h-16 text-xs" value={form.jql} onChange={set("jql")} placeholder="project = ABC AND statusCategory != Done" /></Field>
      <div className="grid gap-3 sm:grid-cols-4">
        <Field label={t("Trường story point")}><input className="input mono" value={form.storyPointField} onChange={set("storyPointField")} placeholder="customfield_10016" /></Field>
        <Field label={t("Loại issue khi tạo từ Copilot")}><input className="input" value={form.issueType} onChange={set("issueType")} /></Field>
        <Field label={t("Lịch cron (trống: 5 phút một lần)")}><input className="input mono" value={form.cron} onChange={set("cron")} placeholder="*/5 * * * *" /></Field>
        <Field label={t("Múi giờ")}><input className="input mono" value={form.timezone} onChange={set("timezone")} /></Field>
      </div>
      <Field label={connection?.hasWebhookSecret ? t("Webhook secret (để trống: giữ secret đã lưu)") : t("Webhook secret (16–200 ký tự, tuỳ chọn)")}>
        <input className="input mono" type="password" value={form.webhookSecret} onChange={set("webhookSecret")} autoComplete="new-password" />
      </Field>
      <div className="text-xs text-fg-muted">{t("Token và webhook secret chỉ ghi: được niêm phong và không bao giờ hiện lại.")}</div>
      <label className="flex items-center gap-2 text-sm"><input type="checkbox" checked={form.enabled} onChange={(e) => setForm({ ...form, enabled: e.target.checked })} />{t("Bật đồng bộ theo lịch")}</label>
      <div className="flex justify-end gap-2">
        <button type="button" className="btn-ghost" onClick={onDone}>{t("Huỷ")}</button>
        <button className="btn-primary" disabled={save.isPending || (!connection && !form.apiToken.trim())}>{t("Lưu kết nối")}</button>
      </div>
    </form>
  );
}

function WebhookGuide() {
  return (
    <div className="mt-4 border-t border-line pt-3">
      <div className="mb-1 text-sm font-medium">{t("Đăng ký webhook Jira")}</div>
      <ol className="list-decimal space-y-1 pl-5 text-sm text-fg-muted">
        <li>{t("Lưu kết nối kèm một webhook secret ngẫu nhiên (ít nhất 16 ký tự).")}</li>
        <li>{t("Trên Jira: Settings → System → WebHooks → Create a WebHook; dán Webhook URL của kết nối ở trên và cùng secret đó.")}</li>
        <li>{t("Chọn sự kiện Issue: created, updated, deleted; có thể giới hạn bằng JQL giống kết nối.")}</li>
        <li>{t("Webhook chỉ cập nhật issue đã nhập; issue mới vào qua lượt nhập theo lịch hoặc nút Chạy nhập ngay.")}</li>
      </ol>
    </div>
  );
}
