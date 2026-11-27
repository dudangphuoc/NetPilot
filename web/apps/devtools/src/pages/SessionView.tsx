import { useEffect, useMemo, useState } from "react";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { Link } from "@tanstack/react-router";
import ReactMarkdown from "react-markdown";
import remarkGfm from "remark-gfm";
import { Brain, Check, ChevronLeft, ChevronRight, Loader2, Sparkles, Wrench, X } from "lucide-react";
import { api, errorMessage, type GetSessionResponse, type RunEventRecord, type RunSummary } from "@copilot/client";
import { Avatar, Card, cx, ErrorBox, Json, locale, money, RelTime, SplitPane, Tabs, t, useWorkspaceId } from "@copilot/ui";
import { ApprovalCard } from "./ApprovalCard";
import { Trace, traceOf } from "./Trace";
import { SessionFlow } from "./SessionFlow";
import { agentName, duration, STATUS, usePeople, whoOf } from "./runView";

/** What the assistant did, in order: reasoning, tool calls, answer text (one entry per message / call). */
type Part =
  | { kind: "reasoning"; id: string; text: string }
  | { kind: "text"; id: string; text: string }
  | { kind: "user"; id: string; text: string }
  | { kind: "tool"; id: string; tool: string; args: string; result?: string; isError?: boolean; approval?: string };

/** S-03: one run as a person reads it — a calm header (who, agent, model, environment, when), key numbers, the
 * conversation as the user saw it (question, reasoning, tools, answer) and on the right the steps, the sequence
 * diagram or the raw events; live through WatchRun; stop / approve on behalf. */
export function SessionView({ runId }: { runId: string }) {
  const [events, setEvents] = useState<RunEventRecord[]>([]);
  const [view, setView] = useState<"steps" | "flow" | "events">("steps");
  const queries = useQueryClient();
  const ws = useWorkspaceId();
  const people = usePeople(ws);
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
  const session = useQuery({ queryKey: ["session", runId], queryFn: () => api.runs.getSession({ runId }), refetchInterval: 5000 });
  const turns = session.data?.runs ?? [];
  const at = turns.findIndex((x) => x.id === runId);
  const cancel = useMutation({ mutationFn: () => api.runs.cancelRun({ runId }), onSettled: () => queries.invalidateQueries({ queryKey: ["run", runId] }) });
  const parts = useMemo(() => partsOf(events), [events]);
  const steps = useMemo(() => traceOf(events), [events]);
  const r = run.data?.run;
  const pending = (run.data?.approvals ?? []).filter((a) => a.status === "pending");
  const active = !!r && ["running", "suspended", "interrupted"].includes(r.status);
  const st = r ? STATUS[r.status] : undefined;
  const who = r ? whoOf(r, people.get(r.userId)) : "";
  const secs = r?.createdAt && r.updatedAt ? Number(r.updatedAt.seconds - r.createdAt.seconds) : 0;
  const tools = steps.reduce((n, s) => n + s.tools.length, 0);
  return (
    <>
      <div className="mb-4 shrink-0">
        <Link to="/sessions" className="mb-2 inline-flex items-center gap-1 text-xs text-fg-muted hover:text-fg"><ChevronLeft size={14} />Sessions</Link>
        <div className="flex flex-wrap items-start gap-3">
          <h1 className="min-w-0 flex-1 text-lg font-semibold">{r ? (r.title || r.question || t("Run của {agent}", { agent: agentName(r.agent) })) : t("Đang tải…")}</h1>
          {st && <span className={cx("inline-flex items-center gap-1.5 rounded-full border border-line px-2.5 py-0.5 text-xs", st.text)}><span className={cx("h-2 w-2 rounded-full", st.dot)} />{t(st.label)}</span>}
          {active && <button className="btn-danger px-3 py-1 text-sm" onClick={() => cancel.mutate()}>{t("Dừng run")}</button>}
        </div>
        {r && (
          <div className="mt-1 flex flex-wrap items-center gap-x-2 text-sm text-fg-muted">
            <Avatar name={who} id={r.userId || r.id} size={18} /><span className="text-fg">{who}</span>
            <span>·</span><span>{agentName(r.agent)}{r.agentVersion > 0 && ` v${r.agentVersion}`}</span>
            {r.model && <><span>·</span><span className="mono text-xs">{r.model}</span></>}
            <span>·</span><span>{r.environment || "prod"}</span>
            <span>·</span><RelTime at={r.createdAt} />
          </div>
        )}
      </div>
      <ErrorBox error={run.error ? errorMessage(run.error) : cancel.error ? errorMessage(cancel.error) : null} />
      {r?.error && <div className="mb-3 shrink-0 rounded-lg border border-rose-300/40 bg-rose-500/10 px-3 py-2 text-sm text-rose-600">{r.error}</div>}
      {r && (
        <dl className="mb-4 grid shrink-0 grid-cols-2 gap-3 sm:grid-cols-5">
          <Num label={t("Token vào")} value={Number(r.inputTokens).toLocaleString(locale())} />
          <Num label={t("Token ra")} value={Number(r.outputTokens).toLocaleString(locale())} />
          <Num label={t("Chi phí")} value={money(r.costMicros)} />
          <Num label={t("Thời lượng")} value={secs > 0 ? duration(secs) : "—"} />
          <Num label={t("Lần gọi model · tool")} value={`${steps.length} · ${tools}`} />
        </dl>
      )}
      <SplitPane id="session" left={
        <Card fill title={turns.length > 1 ? t("Hội thoại · {n} lượt", { n: turns.length }) : t("Hội thoại")}>
          <div className="space-y-4">
            {turns.slice(0, Math.max(at, 0)).map((x, i) => <OtherTurn key={x.id} run={x} n={i + 1} session={session.data!} who={who} />)}
            {turns.length > 1 && <div className="flex items-center gap-2 text-[11px] font-medium uppercase tracking-wide text-primary"><span className="h-px flex-1 bg-primary/30" />{t("Lượt {n} (đang xem)", { n: at + 1 })}<span className="h-px flex-1 bg-primary/30" /></div>}
            {r?.question && (
              <div className="flex justify-end gap-2">
                <div className="max-w-[85%] whitespace-pre-wrap rounded-2xl bg-surface-2 px-4 py-2 text-sm">{r.question}</div>
                <Avatar name={who} id={r.userId || r.id} size={26} />
              </div>
            )}
            {(parts.length > 0 || active) && (
              <div className="flex gap-2">
                <div className="flex h-[26px] w-[26px] shrink-0 items-center justify-center rounded-full bg-primary text-primary-fg"><Sparkles size={13} /></div>
                <div className="min-w-0 flex-1 space-y-2">
                  {parts.map((p) => <PartView key={p.kind + p.id} part={p} />)}
                  {active && r?.status === "running" && <Loader2 size={16} className="animate-spin text-fg-subtle" />}
                </div>
              </div>
            )}
            {turns.slice(at + 1).map((x, i) => <OtherTurn key={x.id} run={x} n={at + i + 2} session={session.data!} who={who} />)}
            {pending.length > 0 && (
              <div className="space-y-2 border-t border-line pt-3">
                <div className="text-sm font-medium">{t("Chờ duyệt (duyệt thay được ghi audit)")}</div>
                {pending.map((a) => <ApprovalCard key={a.id} approval={a} />)}
              </div>
            )}
          </div>
        </Card>} right={
        <Card fill>
          <Tabs tabs={[{ key: "steps", label: t("Các bước") }, { key: "flow", label: t("Sơ đồ") }, { key: "events", label: t("Sự kiện ({n})", { n: events.length }) }]} value={view} onChange={setView} />
          <div className="min-h-0 flex-1 overflow-y-auto pt-1">
            {view === "steps" ? <Trace events={events} runId={runId} finished={!!r && ["completed", "failed", "cancelled"].includes(r.status)} />
              : view === "flow" ? <SessionFlow events={events} /> : <RawEvents events={events} />}
          </div>
        </Card>} />
    </>
  );
}

/** Another turn of the same session (FIX-17): the question and the stored answer, linked to its own trace. */
function OtherTurn({ run: x, n, session, who }: { run: RunSummary; n: number; session: GetSessionResponse; who: string }) {
  const answer = session.messages.find((m) => m.role === "assistant" && m.runId === x.id);
  const question = (answer && session.messages.find((m) => m.id === answer.parentId)?.text) || x.question;
  const st = STATUS[x.status];
  return (
    <div className="space-y-2 rounded-lg border border-line/60 p-3 opacity-90">
      <div className="flex items-center gap-2 text-xs text-fg-subtle">
        <span className={cx("h-2 w-2 rounded-full", st?.dot ?? "bg-slate-400")} />{t("Lượt {n}", { n })}<span>·</span><RelTime at={x.createdAt} />
        {x.model && <><span>·</span><span className="mono">{x.model}</span></>}
        <Link to="/sessions/$runId" params={{ runId: x.id }} className="ml-auto text-primary hover:underline">{t("Xem trace")}</Link>
      </div>
      {question && <div className="flex justify-end gap-2"><div className="max-w-[85%] whitespace-pre-wrap rounded-xl bg-surface-2 px-3 py-1.5 text-sm" title={who}>{question}</div></div>}
      {answer ? <div className="prose-run max-h-60 overflow-y-auto text-sm leading-relaxed"><ReactMarkdown remarkPlugins={[remarkGfm]} skipHtml>{answer.text}</ReactMarkdown></div>
        : x.error ? <div className="text-sm text-rose-600">{x.error}</div> : <div className="text-xs text-fg-subtle">{t(st?.label ?? x.status)}</div>}
    </div>
  );
}

function Num({ label, value }: { label: string; value: string }) {
  return <div className="rounded-lg border border-line bg-surface px-3 py-2"><dt className="text-xs text-fg-muted">{label}</dt><dd className="text-base font-semibold tabular-nums">{value}</dd></div>;
}

function PartView({ part: p }: { part: Part }) {
  if (p.kind === "user") return <div className="flex justify-end"><div className="max-w-[85%] whitespace-pre-wrap rounded-xl bg-surface-2 px-3 py-1.5 text-sm">{p.text}</div></div>;
  if (p.kind === "text") return <div className="prose-run text-sm leading-relaxed"><ReactMarkdown remarkPlugins={[remarkGfm]} skipHtml>{p.text}</ReactMarkdown></div>;
  if (p.kind === "reasoning") return (
    <details className="group rounded-lg border border-line text-sm">
      <summary className="flex cursor-pointer items-center gap-2 px-3 py-1.5 text-fg-muted"><ChevronRight size={14} className="transition group-open:rotate-90" /><Brain size={14} />{t("Suy luận")}
        <span className="ml-auto text-xs text-fg-subtle">{t("{n} ký tự", { n: p.text.length.toLocaleString(locale()) })}</span></summary>
      <div className="max-h-64 overflow-y-auto border-t border-line px-3 py-2 text-xs whitespace-pre-wrap text-fg-muted">{p.text}</div>
    </details>
  );
  const icon = p.result === undefined ? <Loader2 size={13} className="animate-spin" /> : p.isError ? <X size={13} className="text-danger" /> : <Check size={13} className="text-success" />;
  return (
    <details className="group rounded-lg border border-line text-sm">
      <summary className="flex cursor-pointer items-center gap-2 px-3 py-1.5 text-fg-muted"><ChevronRight size={14} className="transition group-open:rotate-90" /><Wrench size={13} />
        <span className="mono text-fg">{p.tool}</span>{p.approval && <span className="text-xs text-amber-600">{p.approval}</span>}<span className="ml-auto">{icon}</span></summary>
      <div className="space-y-2 border-t border-line px-3 py-2">
        <div><div className="mb-0.5 text-[11px] uppercase tracking-wide text-fg-subtle">{t("Tham số")}</div><Json value={p.args || "{}"} /></div>
        {p.result !== undefined && <div><div className="mb-0.5 text-[11px] uppercase tracking-wide text-fg-subtle">{p.isError ? t("Lỗi") : t("Kết quả")}</div><Json value={p.result} /></div>}
      </div>
    </details>
  );
}

function RawEvents({ events }: { events: RunEventRecord[] }) {
  const [selected, setSelected] = useState<RunEventRecord | null>(null);
  return (
    <>
      <ol className="space-y-0.5 text-xs">
        {events.filter((e) => e.type !== "TextDelta" && e.type !== "ReasoningDelta").map((e) => (
          <li key={String(e.seq)}><button className={cx("w-full rounded px-2 py-1 text-left hover:bg-surface-2", selected?.seq === e.seq && "bg-surface-2")} onClick={() => setSelected(e)}>
            <span className="mono text-fg-subtle">#{String(e.seq)}</span> {e.type}
          </button></li>
        ))}
      </ol>
      {selected && <div className="mt-3"><div className="mb-1 text-xs text-fg-muted">#{String(selected.seq)} {selected.type}</div><Json value={selected.payloadJson} /></div>}
    </>
  );
}

/** Rebuilds what the assistant did from the event log, in order: reasoning and text grouped per message, one entry per
 * tool call with its arguments, result and approval. */
function partsOf(events: RunEventRecord[]): Part[] {
  const parts: Part[] = [];
  const tool = (id: string) => parts.find((p): p is Extract<Part, { kind: "tool" }> => p.kind === "tool" && p.id === id);
  for (const e of events) {
    const p = (() => { try { return JSON.parse(e.payloadJson); } catch { return {}; } })();
    const last = parts.at(-1);
    if (e.type === "TextDelta" || e.type === "ReasoningDelta") {
      const kind = e.type === "TextDelta" ? "text" : "reasoning";
      if (last && last.kind === kind && last.id === p.message_id) last.text += p.delta ?? "";
      else parts.push({ kind, id: p.message_id ?? String(e.seq), text: p.delta ?? "" });
    } else if (e.type === "ToolCallStarted") parts.push({ kind: "tool", id: p.call_id, tool: p.tool, args: "" });
    else if (e.type === "ToolCallArguments") { const x = tool(p.call_id); if (x) x.args = p.args_json ?? ""; }
    else if (e.type === "ToolCallCompleted") { const x = tool(p.call_id); if (x) { x.result = p.result_json ?? ""; x.isError = p.is_error; } }
    else if (e.type === "ExternalMessage") parts.push({ kind: p.role === "user" ? "user" : "text", id: String(e.seq), text: p.text ?? "" });
    else if (e.type === "ApprovalRequested") { const x = tool(p.call_id); if (x) x.approval = t("chờ duyệt"); }
  }
  return parts.filter((p) => p.kind !== "text" || p.text.trim());
}
