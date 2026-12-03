import { useState } from "react";
import { errorMessage } from "@copilot/client";
import { ErrorBox, t } from "@copilot/ui";
import { splitRepo, useSaveRepo } from "./settingsRepo";

export function SettingsGitHubTokenRepo() {
  const [repo, setRepo] = useState("");
  const save = useSaveRepo(() => setRepo(""));
  const parsed = splitRepo(repo);
  return (
    <form className="mt-4 space-y-2 border-t border-line pt-4" onSubmit={(e) => { e.preventDefault(); if (parsed) save.mutate({ installation: 0n, ...parsed }); }}>
      <div className="text-xs text-fg-muted">{t("Token của workspace phải đọc được repo; merge và review cần quyền ghi Pull requests và Contents.")}</div>
      <ErrorBox error={save.error ? errorMessage(save.error) : null} />
      <div className="grid gap-2 sm:grid-cols-[1fr_auto]">
        <input className="input mono" placeholder="owner/repo" value={repo} onChange={(e) => setRepo(e.target.value)} aria-label="owner/repo" />
        <button className="btn-primary" disabled={!parsed || save.isPending}>{t("Gắn repo")}</button>
      </div>
    </form>
  );
}
