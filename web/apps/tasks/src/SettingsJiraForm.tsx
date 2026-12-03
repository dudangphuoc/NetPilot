import { useState } from "react";
import { useMutation, useQueryClient } from "@tanstack/react-query";
import { api, errorMessage, errorReason, type JiraConnection } from "@copilot/client";
import { ErrorBox, Field, t, useWorkspaceId } from "@copilot/ui";

function saveError(e: unknown): string {
  return errorReason(e) === "TASKS_JIRA_SITE_CHANGE_HAS_LINKS"
    ? t("Kết nối này đã liên kết issue của site cũ (hoặc đang đồng bộ) nên không đổi được địa chỉ Jira. Hãy tạo kết nối mới cho site khác.")
    : errorMessage(e);
}

export function SettingsJiraForm({ connection, onDone }: { connection?: JiraConnection; onDone: () => void }) {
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
      <Field label={t("JQL (bắt buộc, ORDER BY tự bỏ)")}><textarea className="input mono min-h-16 text-xs" value={form.jql} onChange={set("jql")} placeholder="project = ABC AND statusCategory != Done" /></Field>
      <div className="grid gap-3 sm:grid-cols-2 lg:grid-cols-4">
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
