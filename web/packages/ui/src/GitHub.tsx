import { useEffect, useState } from "react";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { ExternalLink, Github } from "lucide-react";
import { api, errorMessage, type StartTaskGitHubLoginResponse } from "@copilot/client";
import { t } from "./i18n";
import { useWorkspaceId } from "./session";

export function useGitHubStatus() {
  const ws = useWorkspaceId();
  return useQuery({
    queryKey: ["task-github-status", ws],
    queryFn: async () => (await api.tasksGitHub.getTaskGitHubProjectApp({ workspaceId: ws })).app,
    enabled: !!ws,
    staleTime: 30_000,
  });
}

export function useGitHubSettings(on = true) {
  const ws = useWorkspaceId();
  return useQuery({
    queryKey: ["task-github-settings", ws],
    queryFn: () => api.tasksGitHub.getTaskGitHubSettings({ workspaceId: ws }),
    enabled: !!ws && on,
    staleTime: 30_000,
  });
}

export function GitHubConnect({ label }: { label?: string }) {
  const ws = useWorkspaceId();
  const queries = useQueryClient();
  const [flow, setFlow] = useState<StartTaskGitHubLoginResponse | null>(null);
  const [status, setStatus] = useState("");
  const [tick, setTick] = useState(0);
  const [error, setError] = useState("");
  const start = useMutation({
    mutationFn: () => api.tasksGitHub.startTaskGitHubLogin({ workspaceId: ws }),
    onSuccess: (r) => { setFlow(r); setStatus("pending"); setError(""); },
  });
  useEffect(() => {
    if (!flow || status !== "pending") return;
    const timer = setTimeout(() => {
      api.tasksGitHub.pollTaskGitHubLogin({ loginId: flow.loginId }).then(async (r) => {
        if (r.status === "pending") { setTick((n) => n + 1); return; }
        setStatus(r.status);
        if (r.status === "connected") await queries.invalidateQueries({ queryKey: ["task-github-status", ws] });
      }, (e: unknown) => { setError(errorMessage(e)); setStatus("error"); });
    }, Math.max(flow.intervalSeconds, 2) * 1000);
    return () => clearTimeout(timer);
  }, [flow, status, tick, queries, ws]);
  const busy = start.isPending || status === "pending";
  return (
    <div className="space-y-2 text-sm">
      {!busy && (
        <button className="btn-ghost" onClick={() => start.mutate()}><Github size={14} />{label ?? t("Nối GitHub")}</button>
      )}
      {flow && status === "pending" && (
        <div className="space-y-2 rounded-md border border-line bg-surface-2 p-3">
          <div>{t("Mở GitHub và nhập mã dưới đây. Trang này tự cập nhật khi bạn xác nhận xong.")}</div>
          <div className="flex flex-wrap items-center gap-2">
            <code className="input mono w-auto select-all text-base font-semibold tracking-widest">{flow.userCode}</code>
            <button className="btn-ghost" onClick={() => void navigator.clipboard.writeText(flow.userCode)}>{t("Chép")}</button>
            <a className="btn-primary" href={flow.verificationUri} target="_blank" rel="noopener noreferrer"><ExternalLink size={14} />{t("Mở GitHub")}</a>
          </div>
          <div className="text-xs text-fg-muted">{t("Đang chờ xác nhận…")}</div>
        </div>
      )}
      {status === "expired" && <div className="text-xs text-danger">{t("Mã đã hết hạn. Bấm Nối GitHub để thử lại.")}</div>}
      {status === "denied" && <div className="text-xs text-danger">{t("GitHub từ chối kết nối.")}</div>}
      {(error || start.error) && <div className="text-xs text-danger">{error || errorMessage(start.error)}</div>}
    </div>
  );
}
