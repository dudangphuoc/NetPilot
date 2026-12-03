import { useState } from "react";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { ExternalLink } from "lucide-react";
import { api, errorMessage, type TaskFeaturePolicy } from "@copilot/client";
import {
  Badge, Card, Empty, ErrorBox, Field, GitHubConnect, PageHeader, RelTime, Skeleton, StatusBadge, t, useCan, useGitHubStatus, useSession, useWorkspaceId,
} from "@copilot/ui";
import { TasksJira } from "./TasksJira";

const FEATURES: { key: string; label: string; hint: string }[] = [
  { key: "tasks", label: "Quản lý task", hint: "Bật trang Task cho workspace; các tính năng dưới đây cần bật mục này." },
  { key: "tasks-jira", label: "Jira", hint: "Đồng bộ issue với Jira." },
  { key: "tasks-github", label: "GitHub", hint: "Pull request, review và merge trên GitHub." },
  { key: "tasks-history", label: "Lịch sử và release", hint: "Dòng thời gian, ghi chú quyết định, release. Muốn nạp dòng thời gian vào Tri thức (mọi thành viên đọc được), tạo connector loại API đẩy tên tasks-history ở trang Tri thức." },
  { key: "tasks-reports", label: "Template và PDF", hint: "Template theo section và xuất PDF." },
  { key: "tasks-quality", label: "Thống kê chất lượng", hint: "Chỉ số theo tháng cho từng người." },
];

export function Tasks() {
  const ws = useWorkspaceId();
  const can = useCan();
  const queries = useQueryClient();
  const policies = useQuery({ queryKey: ["task-policies", ws], queryFn: () => api.tasks.listTaskPolicies({ workspaceId: ws }), enabled: !!ws });
  const set = useMutation({
    mutationFn: (p: TaskFeaturePolicy) => api.tasks.setTaskPolicy({ workspaceId: ws, feature: p.feature, enabled: !p.enabled, settingsJson: p.settingsJson }),
    onSettled: () => queries.invalidateQueries({ queryKey: ["task-policies", ws] }),
  });
  const byKey = new Map((policies.data?.policies ?? []).map((p) => [p.feature, p]));
  const coreOn = !!byKey.get("tasks")?.enabled;
  return (
    <>
      <PageHeader title={t("Task")} actions={<a className="btn-ghost" href="/tasks/" target="_blank" rel="noopener noreferrer"><ExternalLink size={14} />{t("Mở trang Task")}</a>}>
        {t("Bật hoặc tắt từng tính năng quản lý task cho workspace này. Mặc định tắt.")}
      </PageHeader>
      <ErrorBox error={policies.error ? errorMessage(policies.error) : set.error ? errorMessage(set.error) : null} />
      <Card title={t("Tính năng")}>
        {policies.isLoading ? <Skeleton rows={6} /> : (
          <div className="space-y-2">
            {FEATURES.map((f) => {
              const p = byKey.get(f.key);
              const blocked = f.key !== "tasks" && !coreOn;
              return (
                <div key={f.key} className="flex items-center justify-between gap-3 rounded-md border border-line p-3">
                  <div className="min-w-0">
                    <div className="flex items-center gap-2 font-medium">{t(f.label)}<span className="mono text-xs text-fg-subtle">{f.key}</span></div>
                    <div className="text-xs text-fg-muted">{t(f.hint)}{blocked && p?.enabled ? ` ${t("Chưa có hiệu lực vì Quản lý task đang tắt.")}` : ""}</div>
                    {p?.updatedAt && <div className="text-xs text-fg-subtle">{t("Sửa lần cuối")} <RelTime at={p.updatedAt} /></div>}
                  </div>
                  <div className="flex shrink-0 items-center gap-2">
                    <StatusBadge status={p?.enabled ? "ok" : "cancelled"} />
                    <button className={p?.enabled ? "btn-ghost" : "btn-primary"} disabled={!p || !can("tasks.admin") || set.isPending} onClick={() => p && set.mutate(p)}>
                      {p?.enabled ? t("Tắt") : t("Bật")}
                    </button>
                  </div>
                </div>
              );
            })}
          </div>
        )}
      </Card>
      <TasksJira policy={byKey.get("tasks-jira")} enabled={coreOn && !!byKey.get("tasks-jira")?.enabled} />
      <TasksGitHub enabled={coreOn && !!byKey.get("tasks-github")?.enabled} />
    </>
  );
}

function TasksGitHub({ enabled }: { enabled: boolean }) {
  return (
    <>
      <GitHubApp />
      <Card title={t("Repo GitHub của workspace")} className="mt-4">
        {enabled ? <Repos /> : <Empty>{t("Bật tính năng GitHub ở trên để gắn repo.")}</Empty>}
      </Card>
      <WebhookGuide />
    </>
  );
}

function GitHubApp() {
  const { me } = useSession();
  const status = useGitHubStatus();
  const queries = useQueryClient();
  const [pem, setPem] = useState("");
  const [pemName, setPemName] = useState("");
  const [secret, setSecret] = useState("");
  const [clientSecret, setClientSecret] = useState("");
  const save = useMutation({
    mutationFn: () => api.tasksGitHub.saveTaskGitHubApp({ privateKeyPem: pem, webhookSecret: secret, clientSecret }),
    onSuccess: () => { setPem(""); setPemName(""); setSecret(""); setClientSecret(""); void queries.invalidateQueries({ queryKey: ["task-github-status"] }); },
  });
  const s = status.data;
  return (
    <Card title={t("GitHub App")} className="mt-4">
      <ErrorBox error={status.error ? errorMessage(status.error) : null} />
      {status.isLoading ? <Skeleton rows={3} /> : s && (
        <div className="space-y-2 text-sm">
          <div className="flex flex-wrap items-center gap-2">
            <span className="text-fg-muted">{t("App id và Client id")}</span>
            <StatusBadge status={s.appConfigured ? "ok" : "pending"} />
            {!s.appConfigured && <span className="text-xs text-fg-muted">{t("Đặt TasksGitHub:AppId và TasksGitHub:ClientId trong cấu hình máy chủ (biến môi trường TasksGitHub__AppId, TasksGitHub__ClientId) rồi khởi động lại.")}</span>}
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
      {me.isInstanceAdmin ? (
        <form className="mt-4 space-y-3 border-t border-line pt-4" autoComplete="off" onSubmit={(e) => { e.preventDefault(); save.mutate(); }}>
          <div className="text-xs text-fg-muted">{t("Chỉ ghi: giá trị đã lưu được niêm phong và không bao giờ hiện lại. Lưu lần nữa sẽ thay toàn bộ.")}</div>
          <ErrorBox error={save.error ? errorMessage(save.error) : null} />
          {save.isSuccess && <div className="text-xs text-success">{t("Đã lưu khoá GitHub App.")}</div>}
          <Field label={t("Private key (PEM)")}>
            <div className="space-y-1">
              <input key={pemName || "empty"} className="input text-xs" type="file" accept=".pem,application/x-pem-file,text/plain"
                onChange={(e) => { const file = e.target.files?.[0]; if (file) void file.text().then((text) => { setPem(text); setPemName(file.name); }); }} />
              {pem && <div className="text-xs text-fg-muted">{t("Đã nạp {name} ({n} ký tự). Nội dung khoá không hiển thị.", { name: pemName, n: pem.length })}</div>}
            </div>
          </Field>
          <Field label={t("Webhook secret (16–256 ký tự)")}><input className="input mono" type="password" value={secret} onChange={(e) => setSecret(e.target.value)} autoComplete="new-password" /></Field>
          <Field label={t("Client secret (tuỳ chọn, để làm mới token người dùng)")}><input className="input mono" type="password" value={clientSecret} onChange={(e) => setClientSecret(e.target.value)} autoComplete="new-password" /></Field>
          <div className="flex justify-end"><button className="btn-primary" disabled={!pem.trim() || !secret.trim() || save.isPending}>{t("Lưu khoá")}</button></div>
        </form>
      ) : (
        <div className="mt-3 text-xs text-fg-subtle">{t("Chỉ quản trị viên hệ thống nhập được khoá GitHub App.")}</div>
      )}
    </Card>
  );
}

function Repos() {
  const ws = useWorkspaceId();
  const can = useCan();
  const status = useGitHubStatus();
  const queries = useQueryClient();
  const repos = useQuery({ queryKey: ["task-github-repos", ws], queryFn: () => api.tasksGitHub.listTaskGitHubRepos({ workspaceId: ws }), enabled: !!ws });
  const [installation, setInstallation] = useState("");
  const connected = !!status.data?.userLogin;
  const found = useQuery({
    queryKey: ["task-github-installations", ws, status.data?.userLogin],
    queryFn: () => api.tasksGitHub.listTaskGitHubInstallations({ workspaceId: ws }),
    enabled: !!ws && connected && can("tasks.admin"),
  });
  const [repo, setRepo] = useState("");
  const [owner, name] = repo.trim().split("/");
  const valid = /^\d+$/.test(installation.trim()) && !!owner && !!name && repo.trim().split("/").length === 2;
  const save = useMutation({
    mutationFn: () => api.tasksGitHub.saveTaskGitHubRepo({ workspaceId: ws, installationId: BigInt(installation.trim()), owner: owner.trim(), name: name.trim() }),
    onSuccess: () => { setRepo(""); void queries.invalidateQueries({ queryKey: ["task-github-repos", ws] }); },
  });
  const rows = repos.data?.repos ?? [];
  const installations = found.data?.installations ?? [];
  return (
    <>
      <ErrorBox error={repos.error ? errorMessage(repos.error) : null} />
      {repos.isLoading ? <Skeleton rows={3} /> : rows.length === 0 ? <Empty>{t("Chưa gắn repo nào.")}</Empty> : (
        <div className="space-y-2">
          {rows.map((r) => (
            <div key={r.id} className="flex flex-wrap items-center gap-2 rounded-md border border-line p-3 text-sm">
              <span className="mono font-medium">{r.owner}/{r.name}</span>
              <span className="text-xs text-fg-muted">{t("installation {id}", { id: r.installationId.toString() })}</span>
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
      {can("tasks.admin") && (
        <form className="mt-4 space-y-2 border-t border-line pt-4" onSubmit={(e) => { e.preventDefault(); if (valid) save.mutate(); }}>
          <div className="text-xs text-fg-muted">{t("Người gắn repo phải nối GitHub và thấy được installation đó (cài App vào tổ chức hoặc nhờ chủ tổ chức).")}</div>
          {status.data && !status.data.userLogin && status.data.appConfigured && <div className="text-xs text-fg-muted">{t("Nối GitHub ở mục GitHub App phía trên trước.")}</div>}
          <ErrorBox error={save.error ? errorMessage(save.error) : found.error ? errorMessage(found.error) : null} />
          {connected && found.isSuccess && installations.length === 0 && <div className="text-xs text-fg-muted">{t("Tài khoản GitHub của bạn chưa thấy installation nào của App. Cài App vào tổ chức hoặc nhờ chủ tổ chức.")}</div>}
          <div className="grid gap-2 sm:grid-cols-[12rem_1fr_auto]">
            <select className="input" value={installation} onChange={(e) => setInstallation(e.target.value)} aria-label={t("Installation")} disabled={!connected}>
              <option value="">{found.isLoading ? t("Đang tải…") : t("Chọn installation")}</option>
              {installations.map((i) => <option key={i.id.toString()} value={i.id.toString()}>{i.account} · {i.id.toString()}</option>)}
            </select>
            <input className="input mono" placeholder="owner/repo" value={repo} onChange={(e) => setRepo(e.target.value)} />
            <button className="btn-primary" disabled={!valid || save.isPending || !status.data?.userLogin}>{t("Gắn repo")}</button>
          </div>
        </form>
      )}
    </>
  );
}

function WebhookGuide() {
  const url = `${location.origin}/hooks/github`;
  return (
    <Card title={t("Đăng ký GitHub App")} className="mt-4">
      <div className="mb-3 flex flex-wrap items-center gap-2 text-sm">
        <span className="text-fg-muted">{t("Webhook URL")}</span>
        <code className="input mono w-auto flex-1 select-all text-xs">{url}</code>
        <button className="btn-ghost" onClick={() => void navigator.clipboard.writeText(url)}>{t("Chép")}</button>
      </div>
      <ol className="list-decimal space-y-1 pl-5 text-sm text-fg-muted">
        <li>{t("Trên GitHub: Settings → Developer settings → GitHub Apps → New GitHub App (của tổ chức hoặc cá nhân).")}</li>
        <li>{t("Webhook: bật Active, dán Webhook URL ở trên, đặt một webhook secret ngẫu nhiên (ít nhất 16 ký tự).")}</li>
        <li>{t("Quyền repo: Pull requests đọc và ghi, Contents đọc và ghi, Checks chỉ đọc, Metadata chỉ đọc.")}</li>
        <li>{t("Sự kiện: Pull request, Pull request review, Check suite.")}</li>
        <li>{t("Bật Enable Device Flow để người dùng nối tài khoản và merge nhân danh mình.")}</li>
        <li>{t("Tạo App, ghi App ID và Client ID vào cấu hình máy chủ, sinh private key (.pem) rồi chọn file đó ở form trên cùng webhook secret.")}</li>
        <li>{t("Install App vào tổ chức và chọn các repo được phép; chỉ gắn được repo nằm trong installation.")}</li>
        <li>{t("Bật tính năng GitHub cho workspace, nối GitHub rồi chọn installation và gắn từng repo owner/repo.")}</li>
      </ol>
    </Card>
  );
}
