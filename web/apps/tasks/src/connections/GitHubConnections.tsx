import { useState } from "react";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { api, errorMessage, type GlobalGitHubConnection } from "@copilot/client";
import { Badge, Card, Empty, ErrorBox, Field, RelTime, Skeleton, t } from "@copilot/ui";
import { WebhookUrl } from "./WebhookUrl";

const key = ["global-github"];

export function GitHubConnections() {
  const list = useQuery({ queryKey: key, queryFn: () => api.tasksGitHub.listGlobalGitHubConnections({}) });
  const [editing, setEditing] = useState<GlobalGitHubConnection | "new" | null>(null);
  const rows = list.data?.connections ?? [];
  return (
    <Card title="GitHub" actions={!editing && <button className="btn-primary" onClick={() => setEditing("new")}>{t("Thêm kết nối")}</button>}>
      <div className="flex flex-col gap-3">
        <ErrorBox error={list.error ? errorMessage(list.error) : null} />
        {list.isLoading ? <Skeleton rows={2} /> : rows.length === 0 ? <Empty>{t("Chưa có kết nối GitHub.")}</Empty> : (
          <div className="divide-y divide-line">{rows.map((c) => <Row key={c.id} connection={c} onEdit={() => setEditing(c)} />)}</div>
        )}
        {editing && <GitHubForm key={editing === "new" ? "new" : editing.id} connection={editing === "new" ? undefined : editing} onDone={() => setEditing(null)} />}
      </div>
    </Card>
  );
}

function Row({ connection: c, onEdit }: { connection: GlobalGitHubConnection; onEdit: () => void }) {
  const queries = useQueryClient();
  const test = useMutation({ mutationFn: () => api.tasksGitHub.testGlobalGitHubConnection({ id: c.id }) });
  const sync = useMutation({ mutationFn: () => api.tasksGitHub.syncGlobalGitHubConnection({ id: c.id }), onSuccess: () => void queries.invalidateQueries({ queryKey: key }) });
  const remove = useMutation({ mutationFn: () => api.tasksGitHub.deleteGlobalGitHubConnection({ id: c.id }), onSuccess: () => void queries.invalidateQueries({ queryKey: key }) });
  const r = test.data;
  return (
    <div className="flex flex-col gap-1 py-2 text-sm">
      <div className="flex flex-wrap items-center gap-2">
        <span className="font-medium">{c.name}</span>
        <Badge tone={c.kind === "app" ? "violet" : "sky"}>{c.kind === "app" ? "GitHub App" : "Token"}</Badge>
        <span className="mono text-xs text-fg-muted">{c.kind === "app" ? c.appId : c.tokenLogin}</span>
        <span className="text-xs text-fg-subtle">{t("{n} project", { n: c.projects })}</span>
        <span className="flex flex-wrap gap-2 sm:ml-auto">
          <button className="btn-ghost" onClick={onEdit}>{t("Sửa")}</button>
          <button className="btn-ghost" disabled={test.isPending} onClick={() => test.mutate()}>{t("Thử kết nối")}</button>
          <button className="btn-ghost" disabled={sync.isPending || c.projects === 0} onClick={() => sync.mutate()}>{t("Sync ngay")}</button>
          <button className="btn-ghost text-danger" disabled={remove.isPending || c.projects > 0} onClick={() => remove.mutate()}>{t("Xoá")}</button>
        </span>
      </div>
      <div className="flex flex-wrap gap-x-3 text-xs text-fg-muted">
        <span>{t("Đồng bộ mỗi {n} phút", { n: c.pollMinutes })}</span>
        <span>{t("Lần cuối")}: <RelTime at={c.lastSyncedAt} /></span>
        <span>{t("Lần tới")}: {c.nextSyncAt ? new Date(Number(c.nextSyncAt.seconds) * 1000).toLocaleTimeString() : "—"}</span>
      </div>
      {c.webhookSecretSaved && <WebhookUrl path={c.webhookPath} />}
      <ErrorBox error={sync.error ? errorMessage(sync.error) : test.error ? errorMessage(test.error) : remove.error ? errorMessage(remove.error) : null} />
      {r && (r.ok
        ? <div className="text-xs text-success">{t("Kết nối được với GitHub ({account}).", { account: r.account })}</div>
        : <div className="text-xs text-danger">{r.problems.join(" · ")}</div>)}
    </div>
  );
}

function GitHubForm({ connection, onDone }: { connection?: GlobalGitHubConnection; onDone: () => void }) {
  const queries = useQueryClient();
  const creating = !connection;
  const [f, setF] = useState({
    name: connection?.name ?? "", kind: connection?.kind ?? "app", appId: connection?.appId ?? "", clientId: connection?.clientId ?? "",
    privateKeyPem: "", clientSecret: "", token: "", webhookSecret: "", pollMinutes: String(connection?.pollMinutes ?? 2),
  });
  const set = (k: keyof typeof f) => (e: React.ChangeEvent<HTMLInputElement | HTMLTextAreaElement | HTMLSelectElement>) => setF({ ...f, [k]: e.target.value });
  const save = useMutation({
    mutationFn: () => api.tasksGitHub.saveGlobalGitHubConnection({ id: connection?.id ?? "", ...f, pollMinutes: Number(f.pollMinutes), name: f.name.trim(), appId: f.appId.trim(), clientId: f.clientId.trim() }),
    onSuccess: () => { void queries.invalidateQueries({ queryKey: key }); onDone(); },
  });
  const app = f.kind === "app";
  const poll = Number(f.pollMinutes);
  const hookOk = f.webhookSecret.length === 0 || f.webhookSecret.length >= 16;
  const secrets = hookOk && Number.isInteger(poll) && poll >= 1 && poll <= 60 && (!creating || (app ? !!f.privateKeyPem.trim() : !!f.token.trim()));
  const valid = !!f.name.trim() && (!app || (!!f.appId.trim() && !!f.clientId.trim())) && secrets;
  const keep = creating ? "" : t("Để trống để giữ");
  return (
    <form className="flex flex-col gap-3 border-t border-line pt-3 text-sm" autoComplete="off" onSubmit={(e) => { e.preventDefault(); save.mutate(); }}>
      <div className="grid gap-2 sm:grid-cols-[minmax(0,1fr)_minmax(0,1fr)]">
        <Field label={t("Tên")}><input className="input" value={f.name} onChange={set("name")} /></Field>
        <Field label={t("Loại")}>
          <select className="input" value={f.kind} onChange={set("kind")} disabled={!creating}>
            <option value="app">GitHub App</option>
            <option value="token">Personal access token</option>
          </select>
        </Field>
        {app ? <>
          <Field label="App ID"><input className="input mono" value={f.appId} onChange={set("appId")} /></Field>
          <Field label="Client ID"><input className="input mono" value={f.clientId} onChange={set("clientId")} /></Field>
          <Field label={t("Client secret (tuỳ chọn)")}><input className="input mono" type="password" value={f.clientSecret} onChange={set("clientSecret")} autoComplete="new-password" placeholder={keep} /></Field>
        </> : (
          <Field label="Token"><input className="input mono" type="password" value={f.token} onChange={set("token")} autoComplete="new-password" placeholder={keep} /></Field>
        )}
        <Field label={t("Đồng bộ mỗi (phút, 1–60)")}><input className="input" type="number" min={1} max={60} value={f.pollMinutes} onChange={set("pollMinutes")} /></Field>
      </div>
      {app && (
        <Field label={t("Private key (PEM)")}>
          <textarea className="input mono h-28" value={f.privateKeyPem} onChange={set("privateKeyPem")} placeholder={keep || "-----BEGIN RSA PRIVATE KEY-----"} />
        </Field>
      )}
      <details className="text-sm">
        <summary className="cursor-pointer text-fg-muted" title={t("Không cần webhook: Copilot tự kiểm tra GitHub theo chu kỳ. Webhook chỉ giúp cập nhật tức thì và cần quyền admin repo.")}>{t("Nâng cao: webhook (tuỳ chọn)")}</summary>
        <div className="mt-2 flex flex-col gap-2">
          <Field label={t("Webhook secret (≥ 16 ký tự)")}><input className="input mono" type="password" value={f.webhookSecret} onChange={set("webhookSecret")} autoComplete="new-password" placeholder={keep} /></Field>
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
