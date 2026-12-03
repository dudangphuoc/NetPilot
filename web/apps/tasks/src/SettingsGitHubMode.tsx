import { useState } from "react";
import { useMutation, useQueryClient } from "@tanstack/react-query";
import { api, errorMessage, type TaskGitHubSettings } from "@copilot/client";
import { Badge, Card, ErrorBox, Field, RelTime, Skeleton, StatusBadge, t, useGitHubSettings, useWorkspaceId } from "@copilot/ui";
import { SettingsGitHubTest } from "./SettingsGitHubTest";
import { useProjectCan } from "./projectCan";

export function SettingsGitHubMode() {
  const ws = useWorkspaceId();
  const can = useProjectCan();
  const queries = useQueryClient();
  const settings = useGitHubSettings();
  const s = settings.data?.settings;
  const [mode, setMode] = useState("");
  const [token, setToken] = useState("");
  const [secret, setSecret] = useState("");
  const chosen = mode || s?.mode || "app";
  const save = useMutation({
    mutationFn: () => api.tasksGitHub.saveTaskGitHubSettings({ workspaceId: ws, mode: chosen, token, webhookSecret: secret }),
    onSuccess: () => {
      setToken(""); setSecret(""); setMode("");
      void queries.invalidateQueries({ queryKey: ["task-github-settings", ws] });
      void queries.invalidateQueries({ queryKey: ["task-github-repos", ws] });
    },
  });
  const admin = can("tasks.admin");
  const needsToken = chosen === "token" && !s?.tokenSaved && !token.trim();
  const needsSecret = chosen === "token" && !s?.webhookSecretSaved && !secret.trim();
  return (
    <Card title={t("Cách kết nối GitHub")}>
      <ErrorBox error={settings.error ? errorMessage(settings.error) : save.error ? errorMessage(save.error) : null} />
      {settings.isLoading ? <Skeleton rows={3} /> : (
        <form className="space-y-3 text-sm" autoComplete="off" onSubmit={(e) => { e.preventDefault(); save.mutate(); }}>
          <ModeChoice value={chosen} disabled={!admin || save.isPending} onChange={setMode} />
          {chosen === "token" && <TokenFields saved={s} token={token} secret={secret} disabled={!admin} setToken={setToken} setSecret={setSecret} />}
          {save.isSuccess && <div className="text-xs text-success">{t("Đã lưu cấu hình GitHub của project.")}</div>}
          {admin ? (
            <div className="flex flex-wrap items-center justify-end gap-2">
              <SettingsGitHubTest />
              <button className="btn-primary" disabled={needsToken || needsSecret || save.isPending}>{t("Lưu")}</button>
            </div>
          ) : <div className="text-xs text-fg-subtle">{t("Chỉ quản trị project đổi được cách kết nối.")}</div>}
        </form>
      )}
    </Card>
  );
}

function ModeChoice({ value, disabled, onChange }: { value: string; disabled: boolean; onChange: (mode: string) => void }) {
  const options = [
    { key: "app", label: t("GitHub App"), hint: t("Dùng GitHub App riêng của project; mỗi người nối GitHub (device flow) để merge nhân danh mình.") },
    { key: "token", label: t("Personal access token"), hint: t("Dùng token của project (ghp_… hoặc github_pat_…); merge và review chạy dưới tài khoản chủ token, không cần nối GitHub.") },
  ];
  return (
    <div className="space-y-2">
      {options.map((o) => (
        <label key={o.key} className="flex items-start gap-2 rounded-md border border-line p-3">
          <input type="radio" name="github-mode" checked={value === o.key} disabled={disabled} onChange={() => onChange(o.key)} />
          <span><span className="font-medium">{o.label}</span><span className="block text-xs text-fg-muted">{o.hint}</span></span>
        </label>
      ))}
    </div>
  );
}

function TokenFields({ saved, token, secret, disabled, setToken, setSecret }: {
  saved?: TaskGitHubSettings; token: string; secret: string; disabled: boolean; setToken: (v: string) => void; setSecret: (v: string) => void;
}) {
  return (
    <div className="space-y-3 border-t border-line pt-3">
      <div className="text-xs text-fg-muted">{t("Chỉ ghi: token và webhook secret được niêm phong, không bao giờ hiện lại. Để trống để giữ giá trị đã lưu.")}</div>
      <div className="flex flex-wrap items-center gap-2">
        <span className="text-fg-muted">{t("Token đã lưu")}</span>
        <StatusBadge status={saved?.tokenSaved ? "ok" : "pending"} />
        {saved?.tokenLogin && <Badge tone="emerald">@{saved.tokenLogin}</Badge>}
        <span className="text-fg-muted">{t("Webhook secret")}</span>
        <StatusBadge status={saved?.webhookSecretSaved ? "ok" : "pending"} />
        {saved?.updatedAt && <span className="text-xs text-fg-subtle">{t("Lưu lần cuối")} <RelTime at={saved.updatedAt} /></span>}
      </div>
      <Field label={t("Personal access token (ghp_… hoặc github_pat_…)")}>
        <input className="input mono" type="password" value={token} disabled={disabled} onChange={(e) => setToken(e.target.value)} autoComplete="new-password" />
      </Field>
      <Field label={t("Webhook secret (16–256 ký tự)")}>
        <input className="input mono" type="password" value={secret} disabled={disabled} onChange={(e) => setSecret(e.target.value)} autoComplete="new-password" />
      </Field>
    </div>
  );
}
