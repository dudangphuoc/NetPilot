import { useState } from "react";
import { useQuery } from "@tanstack/react-query";
import { timestampMs } from "@bufbuild/protobuf/wkt";
import { ChevronDown, ChevronRight } from "lucide-react";
import { api, errorMessage, type TaskItemEvent, type TaskWorklog } from "@copilot/client";
import { Empty, ErrorBox, RelTime, Skeleton, t, useWorkspaceId } from "@copilot/ui";
import { usePeople } from "../taskData";
import { Worklog } from "../TaskWorklogs";

const PAGE = 20;
const GROUP_MS = 5000;
const HIDDEN = new Set(["project_id", "key", "workspace_id", "id", "created_at", "updated_at", "version"]);
const PEOPLE = new Set(["assignee_person_id", "reporter_person_id", "creator_person_id"]);

function labelOf(field: string): string {
  switch (field) {
    case "title": return t("Tiêu đề");
    case "description": return t("Mô tả");
    case "status": return t("Trạng thái");
    case "status_category": return t("Nhóm trạng thái");
    case "assignee_person_id": return t("Người làm");
    case "sprint_id": return t("Iteration");
    case "priority": return t("Độ ưu tiên");
    case "due_at": return t("Hạn");
    case "estimate_seconds": return t("Ước lượng (giờ)");
    case "story_points": return t("Story point");
    case "labels": return t("Nhãn");
    case "parent_id": return t("Task cha");
    default: return field.replace(/_id$/, "").replace(/_/g, " ");
  }
}

type Group = { at: number; actor: string; source: string; events: TaskItemEvent[] };
type Entry = { kind: "group"; at: number; group: Group } | { kind: "worklog"; at: number; log: TaskWorklog };

function atOf(e: TaskItemEvent): number {
  return e.at ? timestampMs(e.at) : 0;
}

function groupEvents(events: TaskItemEvent[]): Group[] {
  const sorted = [...events].sort((a, b) => atOf(b) - atOf(a));
  const groups: Group[] = [];
  for (const e of sorted) {
    const last = groups[groups.length - 1];
    if (last && last.actor === e.actorPersonId && last.source === e.source && last.at - atOf(e) <= GROUP_MS) last.events.push(e);
    else groups.push({ at: atOf(e), actor: e.actorPersonId, source: e.source, events: [e] });
  }
  if (groups.length > 0 && groups[groups.length - 1].events.every((e) => !e.oldJson)) groups.pop();
  return groups
    .map((g) => {
      const fields = new Set(g.events.map((e) => e.field));
      return { ...g, events: g.events.filter((e) => !HIDDEN.has(e.field) && !(e.field === "status_category" && fields.has("status"))) };
    })
    .filter((g) => g.events.length > 0);
}

export function TaskActivity({ itemId, version }: { itemId: string; version: number }) {
  const ws = useWorkspaceId();
  const { name } = usePeople();
  const [open, setOpen] = useState(false);
  const [shown, setShown] = useState(PAGE);
  const events = useQuery({ queryKey: ["task-events", ws, itemId, version], queryFn: () => api.tasks.listTaskItemEvents({ workspaceId: ws, itemId, limit: 200 }), enabled: !!ws });
  const logs = useQuery({ queryKey: ["task-worklogs", ws, itemId], queryFn: () => api.tasks.listTaskWorklogs({ workspaceId: ws, itemId, limit: 1000 }), enabled: !!ws });
  const entries: Entry[] = [
    ...groupEvents(events.data?.events ?? []).map((group): Entry => ({ kind: "group", at: group.at, group })),
    ...(logs.data?.worklogs ?? []).map((log): Entry => ({ kind: "worklog", at: log.startedAt ? timestampMs(log.startedAt) : 0, log })),
  ].sort((a, b) => b.at - a.at);
  const error = events.error ?? logs.error;
  return (
    <section className="border-t border-line pt-2">
      <button type="button" className="btn-ghost h-8 px-2 text-sm text-fg-muted" aria-expanded={open} onClick={() => setOpen((v) => !v)}>
        {open ? <ChevronDown size={14} /> : <ChevronRight size={14} />}
        {t("Hoạt động ({n})", { n: entries.length })}
      </button>
      {open && (
        <div className="mt-2">
          <ErrorBox error={error ? errorMessage(error) : null} />
          {events.isLoading || logs.isLoading ? <Skeleton /> : entries.length === 0 ? <Empty>{t("Chưa có hoạt động nào.")}</Empty> : (
            <>
              <ol className="space-y-2 text-sm">
                {entries.slice(0, shown).map((e) => e.kind === "group"
                  ? <GroupLine key={`g:${e.group.events[0].id}`} group={e.group} name={name} />
                  : <Worklog key={`w:${e.log.id}`} log={e.log} />)}
              </ol>
              {entries.length > shown && <button type="button" className="btn-ghost mt-2 w-full text-xs" onClick={() => setShown((n) => n + PAGE)}>{t("Xem thêm")}</button>}
            </>
          )}
        </div>
      )}
    </section>
  );
}

function GroupLine({ group, name }: { group: Group; name: (id: string) => string }) {
  const actor = group.actor ? name(group.actor) : "";
  return (
    <li className="border-t border-line pt-2 first:border-t-0 first:pt-0">
      <div className="flex flex-wrap items-center gap-2 text-xs text-fg-muted">
        {actor && <span className="font-medium text-fg">{actor}</span>}
        {group.source && group.source !== "copilot" && <span className="badge bg-surface-2 text-fg-muted">{group.source}</span>}
        <span className="ml-auto"><RelTime at={group.events[0].at} /></span>
      </div>
      <ul className="mt-1 space-y-0.5 text-xs">
        {group.events.map((e) => <ChangeLine key={e.id} event={e} name={name} />)}
      </ul>
    </li>
  );
}

function ChangeLine({ event, name }: { event: TaskItemEvent; name: (id: string) => string }) {
  const label = labelOf(event.field);
  const opaque = event.field.endsWith("_id") && !PEOPLE.has(event.field);
  if (opaque || event.field === "description") return <li><span className="text-fg-muted">{t("Đã đổi {f}", { f: label })}</span></li>;
  const value = (json: string) => (PEOPLE.has(event.field) ? (parse(json) ? name(parse(json)) : "—") : show(event.field, json));
  return (
    <li className="flex flex-wrap items-baseline gap-1.5">
      <span className="text-fg-muted">{label}:</span>
      {event.oldJson && <><span className="text-fg-subtle line-through">{value(event.oldJson)}</span><span className="text-fg-subtle">→</span></>}
      <span className="break-all">{value(event.newJson)}</span>
    </li>
  );
}

function parse(json: string): string {
  if (!json) return "";
  try {
    const v: unknown = JSON.parse(json);
    return typeof v === "string" ? v : "";
  } catch {
    return json;
  }
}

function show(field: string, json: string): string {
  if (!json) return "—";
  try {
    const value: unknown = JSON.parse(json);
    if (field === "estimate_seconds" && typeof value === "number") return String(Math.round((value / 3600) * 100) / 100);
    if (field === "due_at" && typeof value === "string") return value.slice(0, 10);
    if (Array.isArray(value)) return value.join(", ") || "—";
    if (typeof value === "string") return value.length > 120 ? `${value.slice(0, 120)}…` : value;
    return String(value);
  } catch {
    return json;
  }
}
