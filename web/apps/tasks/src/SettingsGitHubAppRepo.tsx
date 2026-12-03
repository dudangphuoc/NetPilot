import { useState } from "react";
import { useQuery } from "@tanstack/react-query";
import { api, errorMessage } from "@copilot/client";
import { ErrorBox, t, useGitHubStatus, useWorkspaceId } from "@copilot/ui";
import { splitRepo, useSaveRepo } from "./settingsRepo";

export function SettingsGitHubAppRepo() {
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
      <ErrorBox error={save.error ? errorMessage(save.error) : found.error ? errorMessage(found.error) : null} />
      {connected && found.isSuccess && installations.length === 0 && <div className="text-xs text-fg-muted">{t("Tài khoản GitHub của bạn chưa thấy installation nào của App. Cài App vào tổ chức hoặc nhờ chủ tổ chức.")}</div>}
      <div className="grid gap-2 sm:grid-cols-[12rem_1fr_auto]">
        <select className="input" value={installation} onChange={(e) => setInstallation(e.target.value)} aria-label={t("Installation")} disabled={!connected}>
          <option value="">{found.isLoading ? t("Đang tải…") : t("Chọn installation")}</option>
          {installations.map((i) => <option key={i.id.toString()} value={i.id.toString()}>{i.account} · {i.id.toString()}</option>)}
        </select>
        <input className="input mono" placeholder="owner/repo" value={repo} onChange={(e) => setRepo(e.target.value)} aria-label="owner/repo" />
        <button className="btn-primary" disabled={!valid || save.isPending || !connected}>{t("Gắn repo")}</button>
      </div>
    </form>
  );
}
