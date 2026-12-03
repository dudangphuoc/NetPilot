import { useState } from "react";
import { useMutation, useQueryClient } from "@tanstack/react-query";
import { api, errorMessage, type TaskGitHubProjectApp } from "@copilot/client";
import { Card, ErrorBox, Field, RelTime, Skeleton, StatusBadge, t, useGitHubSettings, useGitHubStatus, useWorkspaceId } from "@copilot/ui";

export function SettingsGitHubApp() {
  const status = useGitHubStatus();
  const settings = useGitHubSettings();
  if (settings.data?.settings?.mode === "token") return null;
  return (
    <Card title={t("GitHub App của project")}>
      <ErrorBox error={status.error ? errorMessage(status.error) : null} />
      {status.isLoading ? <Skeleton rows={3} /> : <AppForm key={status.data?.updatedAt?.seconds.toString() ?? "new"} app={status.data} />}
    </Card>
  );
}

function AppForm({ app }: { app?: TaskGitHubProjectApp }) {
  const ws = useWorkspaceId();
  const queries = useQueryClient();
  const [appId, setAppId] = useState(app?.appId ?? "");
  const [clientId, setClientId] = useState(app?.clientId ?? "");
  const [key, setKey] = useState("");
  const [secret, setSecret] = useState("");
  const [clientSecret, setClientSecret] = useState("");
  const save = useMutation({
    mutationFn: () => api.tasksGitHub.saveTaskGitHubProjectApp({
      workspaceId: ws, appId: appId.trim(), clientId: clientId.trim(), privateKeyPem: key, webhookSecret: secret, clientSecret,
    }),
    onSuccess: () => { setKey(""); setSecret(""); setClientSecret(""); void queries.invalidateQueries({ queryKey: ["task-github-status", ws] }); },
  });
  const needsKey = !app?.privateKeySaved && !key.trim();
  const needsSecret = !app?.webhookSecretSaved && !secret.trim();
  const hook = app?.webhookPath ? `${location.origin}${app.webhookPath}` : "";
  return (
    <form className="space-y-3 text-sm" autoComplete="off" onSubmit={(e) => { e.preventDefault(); save.mutate(); }}>
      <div className="text-xs text-fg-muted">{t("Mỗi project dùng GitHub App riêng. Khoá riêng, webhook secret và client secret được niêm phong, không bao giờ hiện lại; để trống để giữ giá trị đã lưu.")}</div>
      <div className="flex flex-wrap items-center gap-2 text-xs">
        <span className="text-fg-muted">{t("Private key")}</span><StatusBadge status={app?.privateKeySaved ? "ok" : "pending"} />
        <span className="text-fg-muted">{t("Webhook secret")}</span><StatusBadge status={app?.webhookSecretSaved ? "ok" : "pending"} />
        <span className="text-fg-muted">{t("Client secret")}</span><StatusBadge status={app?.clientSecretSaved ? "ok" : "pending"} />
        {app?.updatedAt && <span className="text-fg-subtle">{t("Lưu lần cuối")} <RelTime at={app.updatedAt} /></span>}
      </div>
      {hook && (
        <div className="flex flex-wrap items-center gap-2">
          <span className="text-fg-muted">{t("Webhook URL")}</span>
          <code className="input mono w-auto min-w-0 flex-1 select-all break-all text-xs">{hook}</code>
          <button type="button" className="btn-ghost" onClick={() => void navigator.clipboard.writeText(hook)}>{t("Chép")}</button>
        </div>
      )}
      <div className="grid gap-3 sm:grid-cols-2">
        <Field label={t("App ID")}><input className="input mono" value={appId} onChange={(e) => setAppId(e.target.value)} /></Field>
        <Field label={t("Client ID")}><input className="input mono" value={clientId} onChange={(e) => setClientId(e.target.value)} /></Field>
      </div>
      <Field label={t("Private key (PEM)")}>
        <textarea className="input mono h-28" value={key} onChange={(e) => setKey(e.target.value)} placeholder="-----BEGIN RSA PRIVATE KEY-----" />
      </Field>
      <div className="grid gap-3 sm:grid-cols-2">
        <Field label={t("Webhook secret (16–256 ký tự)")}><input className="input mono" type="password" value={secret} onChange={(e) => setSecret(e.target.value)} autoComplete="new-password" /></Field>
        <Field label={t("Client secret (tuỳ chọn)")}><input className="input mono" type="password" value={clientSecret} onChange={(e) => setClientSecret(e.target.value)} autoComplete="new-password" /></Field>
      </div>
      <ErrorBox error={save.error ? errorMessage(save.error) : null} />
      {save.isSuccess && <div className="text-xs text-success">{t("Đã lưu GitHub App của project.")}</div>}
      <div className="flex justify-end"><button className="btn-primary" disabled={!appId.trim() || !clientId.trim() || needsKey || needsSecret || save.isPending}>{t("Lưu")}</button></div>
    </form>
  );
}
