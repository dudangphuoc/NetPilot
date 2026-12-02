import { useQuery } from "@tanstack/react-query";
import { api, errorMessage, type KnowledgeConnector } from "@copilot/client";
import { Badge, Empty, ErrorBox, RelTime, Sheet, Skeleton, t, useWorkspaceId } from "@copilot/ui";
import { runCounts, runStatusLabel, runTone, runTriggerLabel } from "./ConnectorFormat";

function duration(start?: { seconds: bigint }, end?: { seconds: bigint }): string {
  if (!start || !end) return "";
  const s = Math.max(0, Number(end.seconds - start.seconds));
  return s < 60 ? t("{n} giây", { n: s }) : t("{n} phút", { n: Math.round(s / 60) });
}

export function ConnectorRuns({ connector, onClose }: { connector: KnowledgeConnector; onClose: () => void }) {
  const ws = useWorkspaceId();
  const runs = useQuery({
    queryKey: ["kb-connector-runs", ws, connector.id],
    queryFn: () => api.knowledge.listConnectorRuns({ workspaceId: connector.workspaceId || ws, connectorId: connector.id, limit: 20 }),
    refetchInterval: (q) => (q.state.data?.runs.some((r) => r.status === "running") ? 3000 : false),
  });
  const rows = runs.data?.runs ?? [];
  return (
    <Sheet title={t("Lịch sử đồng bộ · {name}", { name: connector.name })} subtitle={t("20 lần gần nhất")} onClose={onClose} wide>
      <ErrorBox error={runs.error ? errorMessage(runs.error) : null} />
      {runs.isLoading ? <Skeleton /> : rows.length === 0 ? <Empty>{t("Chưa chạy lần nào.")}</Empty> : (
        <ul className="space-y-2">
          {rows.map((r) => (
            <li key={r.id} className="space-y-1 rounded-md border border-line p-3 text-sm">
              <div className="flex flex-wrap items-center gap-1.5">
                <Badge tone={runTone[r.status as keyof typeof runTone] ?? "slate"}>{runStatusLabel(r.status)}</Badge>
                <Badge>{runTriggerLabel(r.trigger)}</Badge>
                <span className="text-xs text-fg-muted"><RelTime at={r.startedAt} /></span>
                {r.finishedAt && <span className="text-xs text-fg-subtle">· {duration(r.startedAt, r.finishedAt)}</span>}
              </div>
              <div className="text-xs tabular-nums text-fg-muted">{runCounts(r)}</div>
              {r.cursor && <div className="text-xs text-fg-subtle">{t("Phiên bản nguồn")} <span className="mono break-all" title={r.cursor}>{r.cursor.slice(0, 12)}</span></div>}
              {r.error && <div className="text-xs text-danger break-words">{r.error}</div>}
            </li>
          ))}
        </ul>
      )}
    </Sheet>
  );
}
