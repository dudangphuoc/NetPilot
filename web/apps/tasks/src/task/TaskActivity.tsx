import { useState } from "react";
import { useQuery } from "@tanstack/react-query";
import { timestampMs } from "@bufbuild/protobuf/wkt";
import { Clock } from "lucide-react";
import { api, errorMessage, type TaskItemEvent, type TaskWorklog } from "@copilot/client";
import { Card, Empty, ErrorBox, RelTime, Skeleton, t, useWorkspaceId } from "@copilot/ui";
import { usePeople } from "../taskData";
import { hoursOf, Worklog, WorklogForm } from "../TaskWorklogs";

const PAGE = 20;

type Entry = { kind: "event"; at: number; event: TaskItemEvent } | { kind: "worklog"; at: number; log: TaskWorklog };

export function TaskActivity({ itemId, version, canWrite }: { itemId: string; version: number; canWrite: boolean }) {
  const ws = useWorkspaceId();
  const { name } = usePeople();
  const [shown, setShown] = useState(PAGE);
  const [logging, setLogging] = useState(false);
  const events = useQuery({ queryKey: ["task-events", ws, itemId, version], queryFn: () => api.tasks.listTaskItemEvents({ workspaceId: ws, itemId, limit: 200 }), enabled: !!ws });
  const logs = useQuery({ queryKey: ["task-worklogs", ws, itemId], queryFn: () => api.tasks.listTaskWorklogs({ workspaceId: ws, itemId, limit: 1000 }), enabled: !!ws });
  const worklogs = logs.data?.worklogs ?? [];
  const entries: Entry[] = [
    ...(events.data?.events ?? []).map((event): Entry => ({ kind: "event", at: event.at ? timestampMs(event.at) : 0, event })),
    ...worklogs.map((log): Entry => ({ kind: "worklog", at: log.startedAt ? timestampMs(log.startedAt) : 0, log })),
  ].sort((a, b) => b.at - a.at);
  const total = worklogs.reduce((sum, w) => sum + w.seconds, 0);
  const actions = (
    <span className="flex items-center gap-2">
      {total > 0 && <span className="text-xs text-fg-subtle">{t("Tổng: {h} giờ", { h: hoursOf(total) })}</span>}
      {canWrite && <button type="button" className="btn-ghost h-7 px-2 text-xs" aria-expanded={logging} onClick={() => setLogging((v) => !v)}><Clock size={12} />{t("Ghi giờ")}</button>}
    </span>
  );
  const error = events.error ?? logs.error;
  return (
    <Card title={t("Lịch sử hoạt động")} actions={actions}>
      <ErrorBox error={error ? errorMessage(error) : null} />
      {logging && <div className="mb-3 rounded-md border border-line p-3"><WorklogForm itemId={itemId} onDone={() => setLogging(false)} /></div>}
      {events.isLoading || logs.isLoading ? <Skeleton /> : entries.length === 0 ? <Empty>{t("Chưa có hoạt động nào.")}</Empty> : (
        <>
          <ol className="space-y-2 text-sm">
            {entries.slice(0, shown).map((e) => e.kind === "event"
              ? <EventLine key={`e:${e.event.id}`} event={e.event} actor={name(e.event.actorPersonId)} />
              : <Worklog key={`w:${e.log.id}`} log={e.log} />)}
          </ol>
          {entries.length > shown && <button type="button" className="btn-ghost mt-2 w-full text-xs" onClick={() => setShown((n) => n + PAGE)}>{t("Xem thêm")}</button>}
        </>
      )}
    </Card>
  );
}

function EventLine({ event, actor }: { event: TaskItemEvent; actor: string }) {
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
