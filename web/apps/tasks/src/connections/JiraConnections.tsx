import { useState } from "react";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { api, errorMessage, type GlobalJiraConnection } from "@copilot/client";
import { Card, Empty, ErrorBox, Field, InfoTip, RelTime, Skeleton, t } from "@copilot/ui";
import { WebhookUrl } from "./WebhookUrl";
import { JiraProjectBinder, JiraPullKeys } from "./JiraBind";

const key = ["global-jira"];

export function JiraConnections() {
  const list = useQuery({ queryKey: key, queryFn: () => api.tasksJira.listGlobalJiraConnections({}) });
  const [editing, setEditing] = useState<GlobalJiraConnection | "new" | null>(null);
  const rows = list.data?.connections ?? [];
  return (
    <Card title="Jira" actions={!editing && <button className="btn-primary" onClick={() => setEditing("new")}>{t("Thêm kết nối")}</button>}>
      <div className="flex flex-col gap-3">
        <ErrorBox error={list.error ? errorMessage(list.error) : null} />
        {list.isLoading ? <Skeleton rows={2} /> : rows.length === 0 ? <Empty>{t("Chưa có kết nối Jira.")}</Empty> : (
          <div className="divide-y divide-line">{rows.map((c) => <Row key={c.id} connection={c} onEdit={() => setEditing(c)} />)}</div>
        )}
        {editing && <JiraForm key={editing === "new" ? "new" : editing.id} connection={editing === "new" ? undefined : editing} onDone={() => setEditing(null)} />}
      </div>
    </Card>
  );
}

function Row({ connection: c, onEdit }: { connection: GlobalJiraConnection; onEdit: () => void }) {
  const queries = useQueryClient();
  const test = useMutation({ mutationFn: () => api.tasksJira.testGlobalJiraConnection({ id: c.id }) });
  const sync = useMutation({ mutationFn: () => api.tasksJira.runGlobalJiraSync({ id: c.id }), onSuccess: () => void queries.invalidateQueries({ queryKey: key }) });
  const remove = useMutation({ mutationFn: () => api.tasksJira.deleteGlobalJiraConnection({ id: c.id }), onSuccess: () => void queries.invalidateQueries({ queryKey: key }) });
  const [binding, setBinding] = useState(false);
  return (
    <div className="flex flex-col gap-1 py-2 text-sm">
      <div className="flex flex-wrap items-center gap-2">
        <span className="font-medium">{c.name}</span>
        <span className="mono break-all text-xs text-fg-muted">{c.baseUrl}</span>
        <span className="text-xs text-fg-muted">{c.authEmail}</span>
        <span className="text-xs text-fg-subtle">{t("{n} project", { n: c.projects })}</span>
        <span className="flex flex-wrap gap-2 sm:ml-auto">
          <button className="btn-ghost" onClick={onEdit}>{t("Sửa")}</button>
          <button className="btn-ghost" disabled={sync.isPending || c.projects === 0} onClick={() => sync.mutate()}>{t("Sync ngay")}</button>
          <button className="btn-ghost" disabled={test.isPending} onClick={() => test.mutate()}>{t("Thử kết nối")}</button>
          <button className="btn-ghost" disabled={binding} onClick={() => setBinding(true)}>{t("Gắn project")}</button>
          <button className="btn-ghost text-danger" disabled={remove.isPending || c.projects > 0} onClick={() => remove.mutate()}>{t("Xoá")}</button>
        </span>
      </div>
      <div className="flex flex-wrap gap-x-3 text-xs text-fg-subtle">
        <span>{c.hasWebhook ? t("Webhook + đồng bộ mỗi {n} phút", { n: c.pollMinutes }) : t("Không webhook, đồng bộ mỗi {n} phút", { n: c.pollMinutes })}</span>
        <span>{t("Đồng bộ lần cuối:")} {c.lastSyncAt ? <RelTime at={c.lastSyncAt} /> : t("chưa có")}</span>
        {c.nextRunAt && <span>{t("Lần chạy tới")} <RelTime at={c.nextRunAt} /></span>}
      </div>
      {c.hasWebhook && <WebhookUrl path={c.webhookPath} />}
      <ErrorBox error={test.error ? errorMessage(test.error) : sync.error ? errorMessage(sync.error) : remove.error ? errorMessage(remove.error) : null} />
      {test.data && <div className="text-xs text-success">{t("Kết nối được, tài khoản dịch vụ: {name}", { name: test.data.accountName })}</div>}
      {c.lastError && <div className="text-xs text-danger">{t("Lỗi lần đồng bộ gần nhất:")} {c.lastError}</div>}
      {binding && <JiraProjectBinder globalConnectionId={c.id} onDone={() => setBinding(false)} />}
      {c.projects > 0 && <JiraPullKeys globalConnectionId={c.id} />}
    </div>
  );
}

function JiraForm({ connection, onDone }: { connection?: GlobalJiraConnection; onDone: () => void }) {
  const queries = useQueryClient();
  const [f, setF] = useState({ name: connection?.name ?? "", baseUrl: connection?.baseUrl ?? "", authEmail: connection?.authEmail ?? "", apiToken: "", webhookSecret: "", pollMinutes: String(connection?.pollMinutes ?? 2) });
  const set = (k: keyof typeof f) => (e: React.ChangeEvent<HTMLInputElement>) => setF({ ...f, [k]: e.target.value });
  const poll = Number(f.pollMinutes);
  const save = useMutation({
    mutationFn: () => api.tasksJira.saveGlobalJiraConnection({ id: connection?.id ?? "", ...f, pollMinutes: poll, name: f.name.trim(), baseUrl: f.baseUrl.trim(), authEmail: f.authEmail.trim() }),
    onSuccess: () => { void queries.invalidateQueries({ queryKey: key }); onDone(); },
  });
  const creating = !connection;
  const valid = f.name.trim() && f.baseUrl.trim() && f.authEmail.trim() && Number.isInteger(poll) && poll >= 1 && poll <= 60
    && (f.webhookSecret === "" || f.webhookSecret.length >= 16) && (!creating || f.apiToken);
  return (
    <form className="flex flex-col gap-3 border-t border-line pt-3 text-sm" autoComplete="off" onSubmit={(e) => { e.preventDefault(); save.mutate(); }}>
      <div className="grid gap-2 sm:grid-cols-[minmax(0,1fr)_minmax(0,1fr)]">
        <Field label={t("Tên")}><input className="input" value={f.name} onChange={set("name")} /></Field>
        <Field label="Base URL"><input className="input mono" value={f.baseUrl} onChange={set("baseUrl")} placeholder="https://example.atlassian.net" /></Field>
        <Field label={t("Email tài khoản dịch vụ")}><input className="input" value={f.authEmail} onChange={set("authEmail")} /></Field>
        <Field label="API token"><input className="input mono" type="password" value={f.apiToken} onChange={set("apiToken")} autoComplete="new-password" placeholder={creating ? "" : t("Để trống để giữ")} /></Field>
        <Field label={t("Đồng bộ mỗi (phút, 1–60)")}><input className="input" type="number" min={1} max={60} value={f.pollMinutes} onChange={set("pollMinutes")} /></Field>
      </div>
      <details className="rounded border border-line px-3 py-2" open={!!connection?.hasWebhook}>
        <summary className="cursor-pointer text-fg-muted">{t("Nâng cao: webhook (cần quyền admin Jira)")} <InfoTip label={t("Hướng dẫn")}>{t("Không bắt buộc. Không có webhook thì Copilot tự đọc các issue mới cập nhật theo chu kỳ ở trên.")}</InfoTip></summary>
        <div className="mt-2 flex flex-col gap-2">
          <Field label={t("Webhook secret (≥ 16 ký tự)")}><input className="input mono" type="password" value={f.webhookSecret} onChange={set("webhookSecret")} autoComplete="new-password" placeholder={connection?.hasWebhook ? t("Để trống để giữ") : ""} /></Field>
          {connection && <WebhookUrl path={connection.webhookPath} />}
        </div>
      </details>
      <ErrorBox error={save.error ? errorMessage(save.error) : null} />
      <div className="flex justify-end gap-2">
        <button type="button" className="btn-ghost" onClick={onDone}>{t("Huỷ")}</button>
        <button className="btn-primary" disabled={!valid || save.isPending}>{t("Lưu")}</button>
      </div>
    </form>
  );
}
