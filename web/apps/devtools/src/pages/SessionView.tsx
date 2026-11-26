import { useEffect, useMemo, useState } from "react";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { Link } from "@tanstack/react-router";
import { api, errorMessage, type RunEventRecord } from "@copilot/client";
import { Card, cx, ErrorBox, Json, locale, PageHeader, RelTime, StatusBadge, Tabs, t, useWorkspaceId } from "@copilot/ui";
import { ApprovalCard } from "./ApprovalCard";
import { Trace } from "./Trace";
import { SessionFlow } from "./SessionFlow";

type Turn = { kind: "user" | "assistant" | "tool"; text: string; seq: number };

/** S-03: the conversation as the user sees it + live step timeline (WatchRun stream); stop / approve on behalf. */
export function SessionView({ runId }: { runId: string }) {
  const [events, setEvents] = useState<RunEventRecord[]>([]);
  const [selected, setSelected] = useState<RunEventRecord | null>(null);
  const [view, setView] = useState<"flow" | "trace" | "events">("flow");
  const queries = useQueryClient();
  const run = useQuery({ queryKey: ["run", runId], queryFn: () => api.runs.getRun({ runId, afterSeq: BigInt(Number.MAX_SAFE_INTEGER) }), refetchInterval: 3000 });
  useEffect(() => {
    const abort = new AbortController();
    setEvents([]);
    (async () => {
      try {
        for await (const item of api.runs.watchRun({ runId, afterSeq: 0n }, { signal: abort.signal })) {
          if (item.item.case === "event") { const e = item.item.value; setEvents((prev) => [...prev, e]); }
        }
      } catch { /* stream closed */ }
    })();
    return () => abort.abort();
  }, [runId]);
  const cancel = useMutation({ mutationFn: () => api.runs.cancelRun({ runId }), onSettled: () => queries.invalidateQueries({ queryKey: ["run", runId] }) });
  const turns = useMemo(() => conversation(events), [events]);
  const r = run.data?.run;
  const ws = useWorkspaceId();
  const members = useQuery({ queryKey: ["members", ws], queryFn: () => api.identity.listMembers({ workspaceId: ws }), staleTime: 60_000 });
  const member = members.data?.members.find((m) => m.userId === r?.userId);
  const who = member ? (member.name || member.email) : r?.userId ? t("Người dùng khác") : t("Hệ thống");
  const pending = run.data?.approvals.filter((a) => a.status === "pending") ?? [];
  return (
    <>
      <PageHeader title={r ? (r.title || r.question || t("Run của {agent}", { agent: r.agent === "auto" ? t("Chuyên gia") : r.agent })) : t("Đang tải…")} actions={<>
        <Link to="/sessions" className="btn-ghost">← Sessions</Link>
        {r && ["running", "suspended", "interrupted"].includes(r.status) && <button className="btn-danger" onClick={() => cancel.mutate()}>{t("Dừng run")}</button>}
      </>}>
        {r && <span className="flex flex-wrap items-center gap-x-2 gap-y-1">
          <StatusBadge status={r.status} />
          <span>{who}</span>·<span>{r.agent === "auto" ? t("Chuyên gia") : r.agent}{r.agentVersion > 0 && ` v${r.agentVersion}`}</span>
          {r.model && <>·<span className="mono">{r.model}</span></>}·<span>{r.environment || "prod"}</span>
          ·<span className="tabular-nums">{t("{i} vào · {o} ra", { i: Number(r.inputTokens).toLocaleString(locale()), o: Number(r.outputTokens).toLocaleString(locale()) })}</span>
          ·<RelTime at={r.createdAt} />
          <span className="mono text-xs text-fg-subtle" title={t("Mã run")}>{runId.slice(0, 8)}</span>
        </span>}
        {r?.error && <div className="mt-1 text-rose-600">{r.error}</div>}
      </PageHeader>
      <ErrorBox error={run.error ? errorMessage(run.error) : cancel.error ? errorMessage(cancel.error) : null} />
      <div className={cx("grid min-h-0 flex-1 gap-4 lg:grid-rows-[minmax(0,1fr)]", view === "flow" ? "xl:grid-cols-[minmax(0,2fr)_minmax(0,3fr)]" : "lg:grid-cols-[minmax(0,1fr)_460px]")}>
        <Card fill title={t("Hội thoại")}>
          <div className="space-y-3">
            {turns.map((t) => (
              <div key={t.seq} className={t.kind === "user" ? "ml-auto max-w-[80%] rounded-lg bg-primary/15 px-3 py-2" : t.kind === "tool" ? "rounded-md border border-dashed border-line px-3 py-1.5 text-xs text-fg-muted mono" : "max-w-[90%] whitespace-pre-wrap rounded-lg bg-surface-2 px-3 py-2"}>{t.text}</div>
            ))}
          </div>
          {pending.length > 0 && <div className="mt-4 space-y-2"><div className="text-sm font-medium">{t("Chờ duyệt (duyệt thay được ghi audit)")}</div>{pending.map((a) => <ApprovalCard key={a.id} approval={a} />)}</div>}
        </Card>
        <Card fill title={t("Trace · {n} sự kiện", { n: events.length })}>
          <Tabs tabs={[{ key: "flow", label: t("Luồng") }, { key: "trace", label: "Trace" }, { key: "events", label: t("Sự kiện") }]} value={view} onChange={setView} />
          {view === "flow" ? <div className="min-h-0 flex-1 overflow-y-auto"><SessionFlow events={events} /></div> : view === "trace" ? <div className="min-h-0 flex-1 overflow-y-auto"><Trace events={events} runId={runId} finished={!!r && ["completed", "failed", "cancelled"].includes(r.status)} /></div> : <>
          <ol className="min-h-0 flex-1 space-y-1 overflow-y-auto text-xs">
            {events.filter((e) => e.type !== "TextDelta" && e.type !== "ReasoningDelta").map((e) => (
              <li key={String(e.seq)}><button className="w-full rounded px-2 py-1 text-left hover:bg-surface-2" onClick={() => setSelected(e)}>
                <span className="mono text-fg-subtle">#{String(e.seq)}</span> {e.type}{summary(e)}
              </button></li>
            ))}
          </ol>
          {selected && <div className="mt-3"><div className="mb-1 text-xs text-fg-muted">#{String(selected.seq)} {selected.type}</div><Json value={selected.payloadJson} /></div>}
          </>}
        </Card>
      </div>
    </>
  );
}

function summary(e: RunEventRecord): string {
  try {
    const p = JSON.parse(e.payloadJson);
    return p.tool ? ` · ${p.tool}` : p.code ? ` · ${p.code}` : p.reason ? ` · ${p.reason}` : "";
  } catch { return ""; }
}

/** Rebuilds what the user saw: text deltas grouped by message, tool calls as one line. */
function conversation(events: RunEventRecord[]): Turn[] {
  const turns: Turn[] = [];
  let current: { id: string; turn: Turn } | null = null;
  for (const e of events) {
    const p = (() => { try { return JSON.parse(e.payloadJson); } catch { return {}; } })();
    const seq = Number(e.seq);
    if (e.type === "TextDelta") {
      if (current === null || current.id !== p.message_id) { current = { id: p.message_id, turn: { kind: "assistant", text: "", seq } }; turns.push(current.turn); }
      current.turn.text += p.delta ?? "";
    } else if (e.type === "ToolCallStarted") {
      current = null;
      turns.push({ kind: "tool", text: `⚙ ${p.tool}`, seq });
    } else if (e.type === "ToolCallCompleted") {
      const last = turns.findLast((t) => t.kind === "tool");
      if (last) last.text += ` → ${String(p.result_json ?? "").slice(0, 160)}`;
    }
  }
  return turns;
}
