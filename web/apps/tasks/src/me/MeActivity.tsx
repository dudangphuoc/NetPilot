import { useInfiniteQuery } from "@tanstack/react-query";
import { Link } from "@tanstack/react-router";
import { api, errorMessage, type MyActivity } from "@copilot/client";
import { Badge, Card, Empty, ErrorBox, RelTime, Skeleton, t } from "@copilot/ui";

const pageSize = 100;

function value(json: string): string {
  if (!json) return "∅";
  try {
    const v: unknown = JSON.parse(json);
    if (v === null) return "∅";
    const text = typeof v === "string" ? v : JSON.stringify(v);
    return text.length > 60 ? `${text.slice(0, 60)}…` : text;
  } catch {
    return json;
  }
}

export function MeActivity() {
  const list = useInfiniteQuery({
    queryKey: ["my-activity"],
    initialPageParam: undefined as MyActivity["at"] | undefined,
    queryFn: ({ pageParam }) => api.tasksPortfolio.listMyActivity({ before: pageParam, limit: pageSize }),
    getNextPageParam: (last) => (last.entries.length < pageSize ? undefined : last.entries[last.entries.length - 1]?.at),
  });
  const rows = list.data?.pages.flatMap((p) => p.entries) ?? [];
  return (
    <Card title={t("Thay đổi gần đây của tôi")}>
      <ErrorBox error={list.error ? errorMessage(list.error) : null} />
      {list.isLoading ? <Skeleton rows={4} /> : rows.length === 0 ? <Empty>{t("Bạn chưa thay đổi task nào.")}</Empty> : <>
        <div className="divide-y divide-line">
          {rows.map((e) => (
            <Link key={e.id} to="/p/$projectId/i/$itemId" params={{ projectId: e.projectId, itemId: e.itemId }}
              className="flex flex-wrap items-center gap-2 py-2 text-sm hover:bg-surface-2">
              <span className="w-20 text-xs text-fg-subtle"><RelTime at={e.at} /></span>
              <span className="mono text-xs text-fg-subtle">{e.itemKey}</span>
              <span className="min-w-0 flex-1 truncate">{e.itemTitle}</span>
              <Badge>{e.field}</Badge>
              <span className="truncate text-xs text-fg-muted">{value(e.old)} → {value(e.new)}</span>
              {e.source !== "copilot" && <Badge tone="violet">{e.source}</Badge>}
            </Link>
          ))}
        </div>
        {list.hasNextPage && (
          <button type="button" className="btn-ghost mt-2" disabled={list.isFetchingNextPage} onClick={() => void list.fetchNextPage()}>
            {list.isFetchingNextPage ? t("Đang tải…") : t("Xem thêm")}
          </button>
        )}
      </>}
    </Card>
  );
}
