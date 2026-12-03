import { useState } from "react";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { api, errorMessage, type TaskGitHubSettings, type TestTaskGitHubConnectionResponse } from "@copilot/client";
import {
  Badge, Card, Empty, ErrorBox, Field, GitHubConnect, RelTime, Skeleton, StatusBadge, t, useCan, useGitHubSettings, useGitHubStatus, useSession, useWorkspaceId,
} from "@copilot/ui";

export function TasksGitHub({ enabled }: { enabled: boolean }) {
  const { me } = useSession();
  const settings = useGitHubSettings(enabled);
  const tokenMode = settings.data?.settings?.mode === "token";
  if (!enabled) return <Card title={t("Repo GitHub của workspace")} className="mt-4"><Empty>{t("Bật tính năng GitHub ở trên để cấu hình key và gắn repo.")}</Empty></Card>;
  return (
    <>
      <GitHubMode />
      {(!tokenMode || me.isInstanceAdmin) && <GitHubApp />}
      <Card title={t("Repo GitHub của workspace")} className="mt-4">
        <Repos tokenMode={tokenMode} />
      </Card>
      {tokenMode ? <TokenGuide /> : <WebhookGuide />}
    </>
  );
}

function GitHubMode() {
  const ws = useWorkspaceId();
  const can = useCan();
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
    <Card title={t("Cách kết nối GitHub")} className="mt-4">
      <ErrorBox error={settings.error ? errorMessage(settings.error) : save.error ? errorMessage(save.error) : null} />
      {settings.isLoading ? <Skeleton rows={3} /> : (
        <form className="space-y-3 text-sm" autoComplete="off" onSubmit={(e) => { e.preventDefault(); save.mutate(); }}>
          <ModeChoice value={chosen} disabled={!admin || save.isPending} onChange={setMode} />
          {chosen === "token" && <TokenFields saved={s} token={token} secret={secret} disabled={!admin} setToken={setToken} setSecret={setSecret} />}
          {save.isSuccess && <div className="text-xs text-success">{t("Đã lưu cấu hình GitHub của workspace.")}</div>}
          {admin ? (
            <div className="flex flex-wrap items-center justify-end gap-2">
              <ConnectionTest />
              <button className="btn-primary" disabled={needsToken || needsSecret || save.isPending}>{t("Lưu")}</button>
            </div>
          ) : <div className="text-xs text-fg-subtle">{t("Chỉ quản trị task của workspace đổi được cách kết nối.")}</div>}
        </form>
      )}
    </Card>
  );
}

function ModeChoice({ value, disabled, onChange }: { value: string; disabled: boolean; onChange: (mode: string) => void }) {
  const options = [
    { key: "app", label: t("GitHub App"), hint: t("Dùng GitHub App của máy chủ; mỗi người nối GitHub (device flow) để merge nhân danh mình.") },
    { key: "token", label: t("Personal access token"), hint: t("Dùng token của workspace (ghp_… hoặc github_pat_…); merge và review chạy dưới tài khoản chủ token, không cần nối GitHub.") },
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

function ConnectionTest() {
  const ws = useWorkspaceId();
  const [result, setResult] = useState<TestTaskGitHubConnectionResponse | null>(null);
  const test = useMutation({
    mutationFn: () => api.tasksGitHub.testTaskGitHubConnection({ workspaceId: ws }),
    onSuccess: setResult,
  });
  return (
    <div className="mr-auto flex flex-wrap items-center gap-2">
      <button type="button" className="btn-ghost" disabled={test.isPending} onClick={() => { setResult(null); test.mutate(); }}>{t("Thử kết nối")}</button>
      {test.error && <span className="text-xs text-danger">{errorMessage(test.error)}</span>}
      {result && (result.ok
        ? <span className="text-xs text-success">{t("Kết nối được với GitHub ({account}).", { account: result.account })}</span>
        : <span className="text-xs text-danger">{result.problems.join(" · ")}</span>)}
    </div>
  );
}

function GitHubApp() {
  const { me } = useSession();
  const status = useGitHubStatus();
  const s = status.data;
  return (
    <Card title={t("GitHub App")} className="mt-4">
      <ErrorBox error={status.error ? errorMessage(status.error) : null} />
      {status.isLoading ? <Skeleton rows={3} /> : s && (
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
          <div className="flex flex-wrap items-center gap-2">
            <span className="text-fg-muted">{t("Tài khoản GitHub của bạn")}</span>
            {s.userLogin ? <Badge tone="emerald">@{s.userLogin}</Badge> : s.appConfigured ? <GitHubConnect /> : <span className="text-xs text-fg-subtle">—</span>}
          </div>
        </div>
      )}
      {me.isInstanceAdmin
        ? s && <AppForm key={`${s.appId}:${s.clientId}`} appId={s.appId} clientId={s.clientId} keysSaved={s.keysSaved} />
        : <div className="mt-3 text-xs text-fg-subtle">{t("Chỉ quản trị viên hệ thống nhập được cấu hình GitHub App.")}</div>}
    </Card>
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

function Repos({ tokenMode }: { tokenMode: boolean }) {
  const ws = useWorkspaceId();
  const can = useCan();
  const repos = useQuery({ queryKey: ["task-github-repos", ws], queryFn: () => api.tasksGitHub.listTaskGitHubRepos({ workspaceId: ws }), enabled: !!ws });
  const rows = repos.data?.repos ?? [];
  return (
    <>
      <ErrorBox error={repos.error ? errorMessage(repos.error) : null} />
      {repos.isLoading ? <Skeleton rows={3} /> : rows.length === 0 ? <Empty>{t("Chưa gắn repo nào.")}</Empty> : (
        <div className="space-y-2">
          {rows.map((r) => (
            <div key={r.id} className="flex flex-wrap items-center gap-2 rounded-md border border-line p-3 text-sm">
              <span className="mono font-medium">{r.owner}/{r.name}</span>
              {r.installationId > 0n && <span className="text-xs text-fg-muted">{t("installation {id}", { id: r.installationId.toString() })}</span>}
              {r.allowedMethods.map((m) => <Badge key={m}>{m}</Badge>)}
              <span className="ml-auto flex items-center gap-2 text-xs text-fg-subtle">
                {r.lastStatus && <StatusBadge status={r.lastStatus === "succeeded" ? "ok" : "failed"} />}
                {r.lastSyncedAt ? <>{t("Đối soát")} <RelTime at={r.lastSyncedAt} /></> : t("Chưa đối soát")}
              </span>
              {r.lastError && <div className="w-full text-xs text-danger">{r.lastError}</div>}
            </div>
          ))}
        </div>
      )}
      {can("tasks.admin") && (tokenMode ? <TokenRepoForm /> : <AppRepoForm />)}
    </>
  );
}

function useSaveRepo(onSaved: () => void) {
  const ws = useWorkspaceId();
  const queries = useQueryClient();
  return useMutation({
    mutationFn: (r: { installation: bigint; owner: string; name: string }) =>
      api.tasksGitHub.saveTaskGitHubRepo({ workspaceId: ws, installationId: r.installation, owner: r.owner, name: r.name }),
    onSuccess: () => { onSaved(); void queries.invalidateQueries({ queryKey: ["task-github-repos", ws] }); },
  });
}

function splitRepo(repo: string): { owner: string; name: string } | null {
  const parts = repo.trim().split("/");
  return parts.length === 2 && parts[0].trim() && parts[1].trim() ? { owner: parts[0].trim(), name: parts[1].trim() } : null;
}

function TokenRepoForm() {
  const [repo, setRepo] = useState("");
  const save = useSaveRepo(() => setRepo(""));
  const parsed = splitRepo(repo);
  return (
    <form className="mt-4 space-y-2 border-t border-line pt-4" onSubmit={(e) => { e.preventDefault(); if (parsed) save.mutate({ installation: 0n, ...parsed }); }}>
      <div className="text-xs text-fg-muted">{t("Token của workspace phải đọc được repo; merge và review cần quyền ghi Pull requests và Contents.")}</div>
      <ErrorBox error={save.error ? errorMessage(save.error) : null} />
      <div className="grid gap-2 sm:grid-cols-[1fr_auto]">
        <input className="input mono" placeholder="owner/repo" value={repo} onChange={(e) => setRepo(e.target.value)} />
        <button className="btn-primary" disabled={!parsed || save.isPending}>{t("Gắn repo")}</button>
      </div>
    </form>
  );
}

function AppRepoForm() {
  const ws = useWorkspaceId();
  const status = useGitHubStatus();
  const connected = !!status.data?.userLogin;
  const found = useQuery({
    queryKey: ["task-github-installations", ws, status.data?.userLogin],
    queryFn: () => api.tasksGitHub.listTaskGitHubInstallations({ workspaceId: ws }),
    enabled: !!ws && connected,
  });
  const [installation, setInstallation] = useState("");
  const [repo, setRepo] = useState("");
  const save = useSaveRepo(() => setRepo(""));
  const parsed = splitRepo(repo);
  const valid = /^\d+$/.test(installation.trim()) && !!parsed;
  const installations = found.data?.installations ?? [];
  return (
    <form className="mt-4 space-y-2 border-t border-line pt-4"
      onSubmit={(e) => { e.preventDefault(); if (valid && parsed) save.mutate({ installation: BigInt(installation.trim()), ...parsed }); }}>
      <div className="text-xs text-fg-muted">{t("Người gắn repo phải nối GitHub và thấy được installation đó (cài App vào tổ chức hoặc nhờ chủ tổ chức).")}</div>
      {status.data && !connected && status.data.appConfigured && <div className="text-xs text-fg-muted">{t("Nối GitHub ở mục GitHub App phía trên trước.")}</div>}
      <ErrorBox error={save.error ? errorMessage(save.error) : found.error ? errorMessage(found.error) : null} />
      {connected && found.isSuccess && installations.length === 0 && <div className="text-xs text-fg-muted">{t("Tài khoản GitHub của bạn chưa thấy installation nào của App. Cài App vào tổ chức hoặc nhờ chủ tổ chức.")}</div>}
      <div className="grid gap-2 sm:grid-cols-[12rem_1fr_auto]">
        <select className="input" value={installation} onChange={(e) => setInstallation(e.target.value)} aria-label={t("Installation")} disabled={!connected}>
          <option value="">{found.isLoading ? t("Đang tải…") : t("Chọn installation")}</option>
          {installations.map((i) => <option key={i.id.toString()} value={i.id.toString()}>{i.account} · {i.id.toString()}</option>)}
        </select>
        <input className="input mono" placeholder="owner/repo" value={repo} onChange={(e) => setRepo(e.target.value)} />
        <button className="btn-primary" disabled={!valid || save.isPending || !connected}>{t("Gắn repo")}</button>
      </div>
    </form>
  );
}

function WebhookUrl({ url }: { url: string }) {
  return (
    <div className="mb-3 flex flex-wrap items-center gap-2 text-sm">
      <span className="text-fg-muted">{t("Webhook URL")}</span>
      <code className="input mono w-auto flex-1 select-all text-xs">{url}</code>
      <button className="btn-ghost" onClick={() => void navigator.clipboard.writeText(url)}>{t("Chép")}</button>
    </div>
  );
}

function TokenGuide() {
  const ws = useWorkspaceId();
  return (
    <Card title={t("Tạo token và webhook")} className="mt-4">
      <WebhookUrl url={`${location.origin}/hooks/github?workspace=${ws}`} />
      <ol className="list-decimal space-y-1 pl-5 text-sm text-fg-muted">
        <li>{t("Trên GitHub: Settings → Developer settings → Personal access tokens → Fine-grained tokens → Generate new token (hoặc token classic ghp_… có quyền repo).")}</li>
        <li>{t("Chọn chủ sở hữu là tổ chức chứa repo, chỉ chọn các repo cần gắn.")}</li>
        <li>{t("Quyền repo: Pull requests đọc và ghi, Contents đọc và ghi, Checks chỉ đọc, Metadata chỉ đọc.")}</li>
        <li>{t("Dán token và một webhook secret ngẫu nhiên (ít nhất 16 ký tự) ở mục Cách kết nối GitHub, bấm Lưu rồi Thử kết nối.")}</li>
        <li>{t("Ở mỗi repo: Settings → Webhooks → Add webhook, dán Webhook URL ở trên, Content type application/json, cùng webhook secret; sự kiện Pull requests, Pull request reviews, Check suites.")}</li>
        <li>{t("Gắn từng repo owner/repo ở mục trên. Merge và review đăng lên GitHub chạy dưới tài khoản chủ token.")}</li>
      </ol>
    </Card>
  );
}

function WebhookGuide() {
  return (
    <Card title={t("Đăng ký GitHub App")} className="mt-4">
      <WebhookUrl url={`${location.origin}/hooks/github`} />
      <ol className="list-decimal space-y-1 pl-5 text-sm text-fg-muted">
        <li>{t("Trên GitHub: Settings → Developer settings → GitHub Apps → New GitHub App (của tổ chức hoặc cá nhân).")}</li>
        <li>{t("Webhook: bật Active, dán Webhook URL ở trên, đặt một webhook secret ngẫu nhiên (ít nhất 16 ký tự).")}</li>
        <li>{t("Quyền repo: Pull requests đọc và ghi, Contents đọc và ghi, Checks chỉ đọc, Metadata chỉ đọc.")}</li>
        <li>{t("Sự kiện: Pull request, Pull request review, Check suite.")}</li>
        <li>{t("Bật Enable Device Flow để người dùng nối tài khoản và merge nhân danh mình.")}</li>
        <li>{t("Tạo App, sinh private key (.pem); quản trị viên hệ thống nhập App ID, Client ID, file .pem và webhook secret ở mục GitHub App phía trên.")}</li>
        <li>{t("Install App vào tổ chức và chọn các repo được phép; chỉ gắn được repo nằm trong installation.")}</li>
        <li>{t("Bật tính năng GitHub cho workspace, nối GitHub rồi chọn installation và gắn từng repo owner/repo.")}</li>
      </ol>
    </Card>
  );
}
