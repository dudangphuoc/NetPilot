import { useState } from "react";
import { useMutation } from "@tanstack/react-query";
import { api, errorMessage, type TestTaskGitHubConnectionResponse } from "@copilot/client";
import { t, useWorkspaceId } from "@copilot/ui";

export function SettingsGitHubTest() {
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
