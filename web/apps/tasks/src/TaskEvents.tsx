import { useQuery } from "@tanstack/react-query";
import { api, errorMessage, type TaskItemEvent } from "@copilot/client";
import { Card, Empty, ErrorBox, RelTime, Skeleton, t, useWorkspaceId } from "@copilot/ui";
import { usePeople } from "./taskData";

export function TaskEvents({ itemId, version }: { itemId: string; version: number }) {
  const ws = useWorkspaceId();
  const { name } = usePeople();
  const events = useQuery({ queryKey: ["task-events", ws, itemId, version], queryFn: () => api.tasks.listTaskItemEvents({ workspaceId: ws, itemId, limit: 200 }), enabled: !!ws });
  const rows = events.data?.events ?? [];
  return (
    <Card title={t("Lịch sử thay đổi")} className="mt-4">
      <ErrorBox error={events.error ? errorMessage(events.error) : null} />
      {events.isLoading ? <Skeleton /> : rows.length === 0 ? <Empty>{t("Chưa có thay đổi nào.")}</Empty> : (
        <ol className="space-y-2 text-sm">
          {rows.map((e) => <Event key={e.id} event={e} actor={name(e.actorPersonId)} />)}
        </ol>
      )}
    </Card>
  );
}

function Event({ event, actor }: { event: TaskItemEvent; actor: string }) {
  return (
    <li className="border-t border-line pt-2 first:border-t-0 first:pt-0">
      <div className="flex flex-wrap items-center gap-2 text-xs text-fg-muted">
        <span className="font-medium text-fg">{event.field}</span>
        <span className="badge bg-slate-200 text-slate-700">{event.source}</span>
        {actor && <span>{actor}</span>}
        <span className="ml-auto"><RelTime at={event.at} /></span>
      </div>
      <div className="mt-1 flex flex-wrap items-baseline gap-2 text-xs">
        <span className="text-fg-subtle line-through">{show(event.oldJson)}</span>
        <span className="text-fg-subtle">→</span>
        <span className="break-all">{show(event.newJson)}</span>
      </div>
    </li>
  );
}

function show(json: string): string {
  if (!json) return "∅";
  try {
    const value: unknown = JSON.parse(json);
    if (Array.isArray(value)) return value.join(", ") || "∅";
    if (typeof value === "string") return value.length > 200 ? `${value.slice(0, 200)}…` : value;
    return String(value);
  } catch {
    return json;
  }
}
