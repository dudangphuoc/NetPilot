import { useState } from "react";
import { useMutation, useQueryClient } from "@tanstack/react-query";
import { api, errorMessage } from "@copilot/client";
import { Card, ErrorBox, Field, RelTime, Skeleton, StatusBadge, t, useGitHubStatus, useSession } from "@copilot/ui";

export function TasksGitHub() {
  const { me } = useSession();
  const status = useGitHubStatus();
  const s = status.data;
  return (
    <>
      <Card title={t("GitHub App của máy chủ")} className="mt-4">
        <p className="mb-2 text-xs text-fg-muted">{t("Một GitHub App dùng chung cho mọi workspace chọn chế độ GitHub App.")}</p>
        <ErrorBox error={status.error ? errorMessage(status.error) : null} />
        {status.isLoading ? <Skeleton rows={2} /> : s && (
          <div className="space-y-2 text-sm">
            <div className="flex flex-wrap items-center gap-2">
              <span className="text-fg-muted">{t("App id và Client id")}</span>
              <StatusBadge status={s.appConfigured ? "ok" : "pending"} />
              {s.appId && <span className="mono text-xs text-fg-muted">{s.appId} · {s.clientId}</span>}
            </div>
            <div className="flex flex-wrap items-center gap-2">
              <span className="text-fg-muted">{t("Private key và webhook secret")}</span>
              <StatusBadge status={s.keysSaved ? "ok" : "pending"} />
              {s.keysUpdatedAt && <span className="text-xs text-fg-subtle">{t("Lưu lần cuối")} <RelTime at={s.keysUpdatedAt} /></span>}
            </div>
          </div>
        )}
        {me.isInstanceAdmin
          ? s && <AppForm key={`${s.appId}:${s.clientId}`} appId={s.appId} clientId={s.clientId} keysSaved={s.keysSaved} />
          : <div className="mt-3 text-xs text-fg-subtle">{t("Chỉ quản trị viên hệ thống nhập được cấu hình GitHub App.")}</div>}
      </Card>
      {me.isInstanceAdmin && <AppGuide />}
    </>
  );
}

function AppForm({ appId: savedAppId, clientId: savedClientId, keysSaved }: { appId: string; clientId: string; keysSaved: boolean }) {
  const queries = useQueryClient();
  const [appId, setAppId] = useState(savedAppId);
  const [clientId, setClientId] = useState(savedClientId);
  const [pem, setPem] = useState("");
  const [pemName, setPemName] = useState("");
  const [secret, setSecret] = useState("");
  const [clientSecret, setClientSecret] = useState("");
  const save = useMutation({
    mutationFn: () => api.tasksGitHub.saveTaskGitHubApp({ appId, clientId, privateKeyPem: pem, webhookSecret: secret, clientSecret }),
    onSuccess: () => { setPem(""); setPemName(""); setSecret(""); setClientSecret(""); void queries.invalidateQueries({ queryKey: ["task-github-status"] }); },
  });
  const ready = !!appId.trim() && !!clientId.trim() && (keysSaved || (!!pem.trim() && !!secret.trim()));
  return (
    <form className="mt-4 space-y-3 border-t border-line pt-4" autoComplete="off" onSubmit={(e) => { e.preventDefault(); save.mutate(); }}>
      <div className="text-xs text-fg-muted">{t("Chỉ ghi: khoá và secret đã lưu được niêm phong, không bao giờ hiện lại. Để trống để giữ giá trị đã lưu.")}</div>
      <ErrorBox error={save.error ? errorMessage(save.error) : null} />
      {save.isSuccess && <div className="text-xs text-success">{t("Đã lưu cấu hình GitHub App.")}</div>}
      <div className="grid gap-3 sm:grid-cols-2">
        <Field label={t("App ID")}><input className="input mono" value={appId} onChange={(e) => setAppId(e.target.value)} /></Field>
        <Field label={t("Client ID")}><input className="input mono" value={clientId} onChange={(e) => setClientId(e.target.value)} /></Field>
      </div>
      <Field label={t("Private key (PEM)")}>
        <div className="space-y-1">
          <input key={pemName || "empty"} className="input text-xs" type="file" accept=".pem,application/x-pem-file,text/plain"
            onChange={(e) => { const file = e.target.files?.[0]; if (file) void file.text().then((text) => { setPem(text); setPemName(file.name); }); }} />
          {pem && <div className="text-xs text-fg-muted">{t("Đã nạp {name} ({n} ký tự). Nội dung khoá không hiển thị.", { name: pemName, n: pem.length })}</div>}
        </div>
      </Field>
      <Field label={t("Webhook secret (16–256 ký tự)")}><input className="input mono" type="password" value={secret} onChange={(e) => setSecret(e.target.value)} autoComplete="new-password" /></Field>
      <Field label={t("Client secret (tuỳ chọn, để làm mới token người dùng)")}><input className="input mono" type="password" value={clientSecret} onChange={(e) => setClientSecret(e.target.value)} autoComplete="new-password" /></Field>
      <div className="flex justify-end"><button className="btn-primary" disabled={!ready || save.isPending}>{t("Lưu cấu hình App")}</button></div>
    </form>
  );
}

function AppGuide() {
  const url = `${location.origin}/hooks/github`;
  return (
    <Card title={t("Đăng ký GitHub App")} className="mt-4">
      <div className="mb-3 flex flex-wrap items-center gap-2 text-sm">
        <span className="text-fg-muted">{t("Webhook URL")}</span>
        <code className="input mono w-auto min-w-0 flex-1 select-all break-all text-xs">{url}</code>
        <button className="btn-ghost" onClick={() => void navigator.clipboard.writeText(url)}>{t("Chép")}</button>
      </div>
      <ol className="list-decimal space-y-1 pl-5 text-sm text-fg-muted">
        <li>{t("Trên GitHub: Settings → Developer settings → GitHub Apps → New GitHub App (của tổ chức hoặc cá nhân).")}</li>
        <li>{t("Webhook: bật Active, dán Webhook URL ở trên, đặt một webhook secret ngẫu nhiên (ít nhất 16 ký tự).")}</li>
        <li>{t("Quyền repo: Pull requests đọc và ghi, Contents đọc và ghi, Checks chỉ đọc, Metadata chỉ đọc.")}</li>
        <li>{t("Sự kiện: Pull request, Pull request review, Check suite.")}</li>
        <li>{t("Bật Enable Device Flow để người dùng nối tài khoản và merge nhân danh mình.")}</li>
        <li>{t("Tạo App, sinh private key (.pem); quản trị viên hệ thống nhập App ID, Client ID, file .pem và webhook secret ở mục GitHub App phía trên.")}</li>
        <li>{t("Install App vào tổ chức và chọn các repo được phép; chỉ gắn được repo nằm trong installation.")}</li>
        <li>{t("Bật tính năng GitHub cho workspace; quản trị task nối GitHub, chọn installation và gắn repo ở trang Task → Cài đặt.")}</li>
      </ol>
    </Card>
  );
}
