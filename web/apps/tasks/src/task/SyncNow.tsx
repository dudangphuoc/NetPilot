import { useEffect, useState } from "react";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { timestampMs } from "@bufbuild/protobuf/wkt";
import { AlertCircle, Check, Loader2, RefreshCw } from "lucide-react";
import { api, errorMessage, type ProjectSyncSourceState } from "@copilot/client";
import { cx, InfoTip, t } from "@copilot/ui";

const ACTIVE = new Set(["queued", "running"]);

function sourceLabel(source: string): string {
  return source === "jira" ? "Jira" : source === "github" ? "GitHub" : source;
}

export function SyncNow({ projectId }: { projectId: string }) {
  const queries = useQueryClient();
  const [watching, setWatching] = useState(false);
  const key = ["task-project-sync", projectId];
  const state = useQuery({
    queryKey: key,
    queryFn: () => api.tasksAccess.getProjectSyncState({ projectId }),
    enabled: !!projectId,
    refetchInterval: (q) => (watching || (q.state.data?.sources ?? []).some((s) => ACTIVE.has(s.state)) ? 2000 : false),
  });
  const sources = state.data?.sources ?? [];
  if (sources.length === 0) return null;
  const settled = () => {
    void queries.invalidateQueries({ queryKey: ["task-view-items", projectId] });
    void queries.invalidateQueries({ queryKey: ["task-items"] });
  };
  return <>{sources.map((s) => (
    <SourceButton key={s.source} source={s} onStart={() => { setWatching(true); void queries.invalidateQueries({ queryKey: key }); }}
      onFinish={() => { setWatching(false); settled(); }} projectId={projectId} />
  ))}</>;
}

function SourceButton({ source, projectId, onStart, onFinish }: { source: ProjectSyncSourceState; projectId: string; onStart: () => void; onFinish: () => void }) {
  const finished = source.finishedAt ? timestampMs(source.finishedAt) : 0;
  const [since, setSince] = useState<number | null>(null);
  const request = useMutation({
    mutationFn: () => api.tasksAccess.requestProjectSync({ projectId, source: source.source }),
    onSuccess: () => { setSince(finished); onStart(); },
  });
  const active = ACTIVE.has(source.state);
  useEffect(() => {
    if (since !== null && !active && finished > since) { setSince(null); onFinish(); }
  }, [since, active, finished, onFinish]);
  const label = sourceLabel(source.source);
  return (
    <span className="inline-flex items-center gap-1">
      <button type="button" className="btn-ghost h-8 text-xs" disabled={active || since !== null || request.isPending} onClick={() => request.mutate()}
        title={t("Đồng bộ {source} ngay", { source: label })}>
        <RefreshCw size={14} className={cx(active && "animate-spin")} />{t("Sync ngay · {source}", { source: label })}
      </button>
      <StateChip state={source} error={request.error ? errorMessage(request.error) : ""} />
    </span>
  );
}

function StateChip({ state, error }: { state: ProjectSyncSourceState; error: string }) {
  const failed = error || (state.state === "failed" ? state.error || t("Đồng bộ lỗi") : "");
  if (failed) return <span className="inline-flex items-center gap-0.5"><span className="badge inline-flex items-center gap-1 bg-rose-100 text-rose-700"><AlertCircle size={12} />{t("Đồng bộ lỗi")}</span><InfoTip label={t("Đồng bộ lỗi")} align="right">{failed}</InfoTip></span>;
  if (state.state === "queued") return <span className="badge inline-flex items-center gap-1 bg-slate-200 text-slate-700"><Loader2 size={12} className="animate-spin" />{t("Đang chờ")}</span>;
  if (state.state === "running") return <span className="badge inline-flex items-center gap-1 bg-sky-100 text-sky-700"><Loader2 size={12} className="animate-spin" />{t("Đang đồng bộ")}</span>;
  if (state.state === "succeeded") {
    return (
      <span className="inline-flex items-center gap-0.5">
        <span className="badge inline-flex items-center gap-1 bg-emerald-100 text-emerald-700"><Check size={12} />{t("Xong · {n}", { n: state.count })}</span>
        {state.error && <InfoTip label={t("Đồng bộ lỗi")} align="right">{state.error}</InfoTip>}
      </span>
    );
  }
  return null;
}
