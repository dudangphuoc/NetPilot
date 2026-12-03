import { Link } from "@tanstack/react-router";
import { useQuery } from "@tanstack/react-query";
import { api, errorMessage } from "@copilot/client";
import { Badge, Card, Empty, ErrorBox, RelTime, Skeleton, t, useWorkspaceId } from "@copilot/ui";

export function TaskReleases({ itemId }: { itemId: string }) {
  const ws = useWorkspaceId();
  const releases = useQuery({
    queryKey: ["task-item-releases", ws, itemId],
    queryFn: () => api.tasksHistory.listTaskItemReleases({ workspaceId: ws, itemId }),
    enabled: !!ws,
  });
  const rows = releases.data?.releases ?? [];
  if (!releases.error && rows.length === 0) return null;
  return (
    <Card title={t("Release")}>
      <ErrorBox error={releases.error ? errorMessage(releases.error) : null} />
      {releases.isLoading ? <Skeleton /> : releases.error ? null : rows.length === 0 ? <Empty>{t("Task chưa nằm trong release nào.")}</Empty> : (
        <div className="space-y-2">
          {rows.map((r) => (
            <Link key={r.id} to="/releases/$releaseId" params={{ releaseId: r.id }}
              className="flex flex-wrap items-center gap-2 rounded-md border border-line bg-surface p-2 text-sm hover:bg-surface-2">
              <span className="mono font-semibold">{r.version}</span>
              {r.status === "published" ? <Badge tone="emerald">{t("Đã publish · bản {n}", { n: r.revision })}</Badge> : <Badge tone="amber">{t("Nháp")}</Badge>}
              <span className="min-w-0 flex-1 truncate">{r.title}</span>
              <span className="text-xs text-fg-subtle"><RelTime at={r.publishedAt ?? r.updatedAt} /></span>
            </Link>
          ))}
        </div>
      )}
    </Card>
  );
}
