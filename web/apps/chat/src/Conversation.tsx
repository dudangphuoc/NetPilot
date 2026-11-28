import { useCallback, useEffect, useLayoutEffect, useMemo, useRef, useState } from "react";
import { useQuery, useQueryClient } from "@tanstack/react-query";
import { useNavigate } from "@tanstack/react-router";
import { Archive, ArrowDown, ArrowUp, BarChart3, Check, ChevronDown, ChevronLeft, ChevronRight, Copy, FileText, Library, Menu, Paperclip, Pencil, RefreshCw, Square, Sun } from "lucide-react";
import { FileChip, parseMessage, UserText, useUploads } from "./Attachments";
import { Feedback } from "./Feedback";
import { api, errorMessage, type Compaction, type RunInsight, type ThreadMessage } from "@copilot/client";
import { DotField, LogoMark, cx, getLanguage, locale, money, useSession, useWorkspaceId, t as tr } from "@copilot/ui";
import { Activity } from "./Activity";
import { RunGraph } from "./RunGraph";
import { GeneratedFiles } from "./GeneratedFiles";
import { ModelChip, ModelMenu, useModels } from "./ModelMenu";
import { citesOf } from "./citations";
import { ContextMeter, ContextPanel } from "./ContextPanel";
import { compact, contextOf, percent, seconds, type ContextView } from "./context";
import { Markdown } from "./Markdown";
import { branch, type Node } from "./tree";
import { useLiveRun, type LiveApproval, type LiveRun, type LiveUsage } from "./useLiveRun";

const ROOT = "00000000-0000-0000-0000-000000000000";
const COMPACT = /^\/compact(?:\s+([\s\S]*))?$/;

function stored(key: string, fallback = ""): string {
  try { return localStorage.getItem(key) ?? fallback; } catch { return fallback; }
}
function store(key: string, value: string) {
  try { if (value) localStorage.setItem(key, value); else localStorage.removeItem(key); } catch { /* private mode */ }
}

/** One conversation (or a new one when threadId is undefined): the chosen branch with each turn's activity and usage,
 * compaction markers, the live run, the context meter / view and the composer. */
export function Conversation({ threadId, onMenu }: { threadId?: string; onMenu: () => void }) {
  const ws = useWorkspaceId();
  const queries = useQueryClient();
  const navigate = useNavigate();
  const thread = useQuery({ queryKey: ["thread", threadId], queryFn: () => api.threads.getThread({ threadId: threadId! }), enabled: !!threadId });
  const insights = useQuery({
    queryKey: ["insights", threadId], queryFn: () => api.threads.getThreadInsights({ threadId: threadId! }), enabled: !!threadId,
    refetchInterval: (q) => (q.state.data?.compactions.some((c) => c.status === "pending" || c.status === "running") ? 2500 : false),
  });
  const [picked, setPicked] = useState<Record<string, string>>({});
  const [pending, setPending] = useState<{ anchor: string; text?: string } | null>(null);
  const [error, setError] = useState<string | null>(null);
  const [panel, setPanel] = useState(false);
  const [model, setModelState] = useState(() => stored("copilot.model"));
  const setModel = (m: string) => { setModelState(m); store("copilot.model", m); };
  const settled = useCallback(() => {
    void queries.invalidateQueries({ queryKey: ["thread"] });
    void queries.invalidateQueries({ queryKey: ["threads"] });
    void queries.invalidateQueries({ queryKey: ["insights"] });
    // The model-written title lands a few seconds after the first answer.
    window.setTimeout(() => void queries.invalidateQueries({ queryKey: ["threads"] }), 6000);
  }, [queries]);
  const { live, start, follow, stop, decide, clear } = useLiveRun(settled);

  useEffect(() => { setPicked({}); setPending(null); clear(); setError(null); }, [threadId, clear]);

  // A reopened conversation whose run is still going (or waits for approval) is followed from the start of that run.
  const resumed = useRef<string>("");
  useEffect(() => {
    if (!threadId || resumed.current === threadId) return;
    resumed.current = threadId;
    void api.runs.listRuns({ workspaceId: ws, limit: 50 }).then((r) => {
      const open = r.runs.find((x) => x.threadId === threadId && (x.status === "running" || x.status === "suspended"));
      if (open) { setPending({ anchor: "*" }); follow(open.id, true); }
    }).catch(() => undefined);
  }, [threadId, ws, follow]);

  const messages = thread.data?.messages ?? [];
  const nodes = useMemo(() => branch(messages, picked), [messages, picked]);
  const busy = live?.status === "streaming";
  const agent = thread.data?.thread?.agent && thread.data.thread.agent !== "auto" ? thread.data.thread.agent : "";
  const runs = useMemo(() => new Map((insights.data?.runs ?? []).map((r) => [r.runId, r])), [insights.data]);
  const compactions = insights.data?.compactions ?? [];

  // Context: the last turn on the visible branch (and a compaction right after it, which shrinks the next request).
  const lastAnswer = [...nodes].reverse().find((n) => n.message.role === "assistant")?.message;
  const after = compactions.filter((c) => c.uptoMessageId === nodes.at(-1)?.message.id).at(-1);
  const view = contextOf(lastAnswer ? runs.get(lastAnswer.runId) : undefined, insights.data, after,
    { system: tr("System prompt"), tools: tr("Tool"), summary: tr("Bản tóm tắt"), messages: tr("Lịch sử tin nhắn") });

  const compactNow = async (instructions: string) => {
    if (!threadId) return;
    await api.threads.compactThread({ threadId, messageId: nodes.at(-1)?.message.id ?? "", instructions });
    await queries.invalidateQueries({ queryKey: ["insights", threadId] });
  };

  const send = async (raw: string, parentId?: string, extraFiles: string[] = []) => {
    setError(null);
    const command = COMPACT.exec(raw.trim());
    if (command && !parentId && extraFiles.length === 0) {
      if (!threadId) { setError(tr("Chưa có gì để tóm tắt.")); return; }
      try { await compactNow(command[1]?.trim() ?? ""); } catch (e) { setError(errorMessage(e)); }
      return;
    }
    const parsed = parseMessage(raw);
    const fileIds = [...parsed.files.map((f) => f.id), ...extraFiles];
    const text = parsed.body.trim() || (fileIds.length ? tr("Xem tệp đính kèm.") : "");
    const parent = parentId ?? nodes.at(-1)?.message.id ?? "";
    setPending({ anchor: parent === ROOT ? "" : parent, text });
    if (parent) setPicked((p) => { const next = { ...p }; delete next[parent === ROOT ? "" : parent]; return next; });
    await start((signal) => api.chat.stream({ agent, workspaceId: ws, threadId: threadId ?? "", parentMessageId: parent, messages: [{ role: "user", text }], fileIds, model }, { signal }),
      (turn) => { if (!threadId) void navigate({ to: "/t/$threadId", params: { threadId: turn.threadId }, replace: true }); });
  };

  const regenerate = async (question: ThreadMessage, with_?: string) => {
    setError(null);
    setPending({ anchor: question.id });
    setPicked((p) => { const next = { ...p }; delete next[question.id]; return next; });
    await start((signal) => api.chat.regenerate({ threadId: threadId!, userMessageId: question.id, model: with_ ?? model }, { signal }), () => undefined);
  };

  // While a turn is live, the branch is cut at its anchor and the live exchange is drawn after it.
  const visible = pending && live ? cut(nodes, pending.anchor) : nodes;
  const done = live && (live.status === "done" || live.status === "stopped") && messages.some((m) => m.runId === live.runId);
  useEffect(() => { if (done) { setPending(null); clear(); } }, [done, clear]);
  // The run ended but its answer is not in the thread yet: a message sent now would hang off the old last node and land
  // on a side branch, so sending waits (a fraction of a second) until the thread has the answer.
  const settling = !!pending && !!live && (live.status === "done" || live.status === "stopped") && !done;

  const empty = !threadId && visible.length === 0 && !(pending && live);
  const composer = (
    <Composer key={threadId ?? "new"} threadId={threadId} busy={busy} settling={settling} workspaceId={ws} view={view} autoPercent={insights.data?.autoCompactPercent ?? 0}
      model={model} onModel={setModel} large={empty}
      onSend={(t, files) => void send(t, undefined, files)} onStop={() => void stop()} />
  );
  return (
    <div className="relative isolate flex h-full flex-col">
      {/* C-47: the dot field answers the pointer on a new conversation; once one is open the page is plain again. */}
      <DotField active={empty} className="-z-10 [mask-image:radial-gradient(ellipse_70%_65%_at_50%_45%,black_30%,transparent_80%)]" />
      <header className="flex h-14 items-center gap-2 border-b border-line/60 bg-bg/70 px-4 backdrop-blur">
        <button className="grid size-9 place-items-center rounded-lg text-fg-muted hover:bg-surface-2 md:hidden" onClick={onMenu} aria-label={tr("Hội thoại")}><Menu size={18} /></button>
        <div className="min-w-0 flex-1 truncate text-sm font-medium">{thread.data?.thread?.title ?? (threadId ? "" : tr("Cuộc trò chuyện mới"))}</div>
        {threadId && <ContextMeter view={view} onOpen={() => setPanel(true)} />}
      </header>
      {empty ? <Welcome composer={composer} error={error} onPick={(q) => void send(q)} /> : <>
      <Messages
        nodes={visible} runs={runs} compactions={compactions} live={pending && live ? { ...live, question: pending.text } : null} busy={busy}
        onPick={(parent, id) => setPicked((p) => ({ ...p, [parent]: id }))}
        onEdit={(m, text) => void send(text, m.parentId || ROOT)}
        onRegenerate={(m, with_) => void regenerate(m, with_)}
        onDecide={(a, ok, args) => decide(a, ok, args).catch((e) => setError(errorMessage(e)))}
      />
      {(error || thread.error) && <div className="mx-auto w-full max-w-3xl px-4 pb-2 text-sm text-danger">{error ?? errorMessage(thread.error)}</div>}
      {composer}
      </>}
      {panel && <ContextPanel view={view} insights={insights.data} onCompact={compactNow} onClose={() => setPanel(false)} />}
    </div>
  );
}

/** New conversation: a greeting, the composer in the middle of the screen and a few starters (one click sends). */
function Welcome({ composer, error, onPick }: { composer: React.ReactNode; error: string | null; onPick: (q: string) => void }) {
  const { me } = useSession();
  const words = me.name.trim().split(/\s+/);
  const first = (getLanguage() === "vi" ? words.at(-1) : words[0]) ?? "";
  const starters = [
    { icon: <Library size={16} />, title: tr("Tra cứu tài liệu nội bộ"), q: tr("Tóm tắt các quy định chính trong kho tri thức của workspace.") },
    { icon: <FileText size={16} />, title: tr("Đọc và tóm tắt file"), q: tr("Tôi sẽ đính kèm một file, hãy tóm tắt các ý chính và việc cần làm.") },
    { icon: <BarChart3 size={16} />, title: tr("Vẽ biểu đồ từ số liệu"), q: tr("Vẽ biểu đồ cột doanh thu 6 tháng: 120, 135, 150, 142, 170, 220.") },
    { icon: <Sun size={16} />, title: tr("Giờ và thời tiết"), q: tr("Bây giờ là mấy giờ UTC và thời tiết ở Huế thế nào?") },
  ];
  return (
    <div className="flex flex-1 flex-col items-center overflow-y-auto px-4">
      <div className="my-auto w-full max-w-3xl py-8">
        <div className="mb-8 text-center">
          <LogoMark size={40} className="mx-auto mb-5 text-fg" />
          <h1 className="text-3xl font-medium tracking-[-0.03em] sm:text-4xl">{first ? tr("Chào {name},", { name: first }) : tr("Xin chào,")} <span className="text-fg-muted">{tr("hôm nay mình làm gì?")}</span></h1>
          <p className="mt-2 text-sm text-fg-muted">{tr("Hỏi bất cứ điều gì, đính kèm file, hoặc chọn một gợi ý bên dưới.")}</p>
        </div>
        {composer}
        {error && <div className="mt-2 text-center text-sm text-danger">{error}</div>}
        <div className="mx-auto mt-6 grid max-w-3xl gap-3 px-4 sm:grid-cols-2">
          {starters.map((s) => (
            <button key={s.title} className="suggestion" onClick={() => onPick(s.q)}>
              <div className="flex items-center gap-2 text-sm font-medium"><span className="text-primary">{s.icon}</span>{s.title}</div>
              <div className="mt-1 line-clamp-2 text-xs text-fg-muted">{s.q}</div>
            </button>
          ))}
        </div>
      </div>
    </div>
  );
}

/** Branch shown before the live exchange: up to the anchor message; "" = new thread (nothing); "*" = all of it. */
function cut(nodes: Node[], anchor: string) {
  if (anchor === "*") return nodes;
  if (!anchor) return [];
  const i = nodes.findIndex((n) => n.message.id === anchor);
  return i < 0 ? nodes : nodes.slice(0, i + 1);
}

function Messages({ nodes, runs, compactions, live, busy, onPick, onEdit, onRegenerate, onDecide }: {
  nodes: Node[]; runs: Map<string, RunInsight>; compactions: Compaction[]; live: (LiveRun & { question?: string }) | null; busy: boolean;
  onPick: (parent: string, id: string) => void; onEdit: (m: ThreadMessage, text: string) => void; onRegenerate: (m: ThreadMessage, model?: string) => void;
  onDecide: (a: LiveApproval, ok: boolean, args?: string) => void;
}) {
  const scroller = useRef<HTMLDivElement>(null);
  const [stuck, setStuck] = useState(true);
  useEffect(() => { if (stuck) scroller.current?.scrollTo({ top: scroller.current.scrollHeight }); }, [nodes, live, stuck, runs]);
  const onScroll = () => { const el = scroller.current!; setStuck(el.scrollHeight - el.scrollTop - el.clientHeight < 80); };
  // Messages up to the latest finished compaction on this branch are no longer sent verbatim.
  const markers = new Map(compactions.map((c) => [c.uptoMessageId, c]));
  const cutAt = nodes.map((n) => markers.get(n.message.id)?.status === "done").lastIndexOf(true);
  return (
    <div className="relative flex-1 overflow-x-hidden overflow-y-auto" ref={scroller} onScroll={onScroll}>
      <div className="mx-auto max-w-3xl px-4 py-8" aria-live="polite">
        {nodes.map((n, i) => (
          <div key={n.message.id} className={cx(i <= cutAt && "opacity-60")}>
            {n.message.role === "user"
              ? <TurnStart first={i === 0}><UserMessage node={n} disabled={busy} onPick={onPick} onEdit={onEdit} /></TurnStart>
              : <AssistantMessage node={n} insight={runs.get(n.message.runId)} question={nodes[i - 1]?.message} disabled={busy} onPick={onPick} onRegenerate={onRegenerate} />}
            {markers.get(n.message.id) && <CompactionMarker c={markers.get(n.message.id)!} />}
          </div>
        ))}
        {live && <>
          {live.question && <TurnStart first={nodes.length === 0}><UserText text={live.question} /></TurnStart>}
          <LiveAnswer live={live} onDecide={onDecide} />
        </>}
      </div>
      {!stuck && <button className="absolute bottom-3 left-1/2 grid size-9 -translate-x-1/2 place-items-center rounded-full border border-line bg-surface shadow-lg hover:bg-surface-2" onClick={() => setStuck(true)} aria-label={tr("Về cuối")}><ArrowDown size={16} /></button>}
    </div>
  );
}

/** A turn opens with the user's message; turns are separated by a rule so each exchange reads as one block. */
function TurnStart({ first, children }: { first: boolean; children: React.ReactNode }) {
  return <div className={cx("pb-5", !first && "mt-8")}>{children}</div>;
}

function CompactionMarker({ c }: { c: Compaction }) {
  const [open, setOpen] = useState(false);
  const label = c.status === "done"
    ? tr("Đã tóm tắt {n} tin nhắn · {a} → {b} token", { n: c.messages, a: compact(c.tokensBefore), b: compact(c.tokensAfter) })
    : c.status === "failed" ? tr("Tóm tắt lỗi: {e}", { e: c.error }) : tr("Đang tóm tắt hội thoại…");
  return (
    <div className="my-5 opacity-100">
      <div className="flex items-center gap-3 text-xs text-fg-muted">
        <div className="h-px flex-1 bg-line" />
        <button className="inline-flex items-center gap-1.5 rounded-md border border-line px-3 py-1 hover:text-fg" onClick={() => setOpen(!open)} disabled={!c.summary}>
          <Archive size={12} /> {label}{c.trigger === "auto" && ` · ${tr("tự động")}`}
        </button>
        <div className="h-px flex-1 bg-line" />
      </div>
      {open && c.summary && <div className="mt-2 rounded-lg border border-line bg-surface p-3 text-sm"><Markdown text={c.summary} /></div>}
      {c.status === "done" && <p className="mt-1 text-center text-[11px] text-fg-subtle">{tr("Các tin nhắn phía trên chỉ còn được gửi cho model dưới dạng bản tóm tắt.")}</p>}
    </div>
  );
}

function SiblingNav({ node, onPick }: { node: Node; onPick: (parent: string, id: string) => void }) {
  if (node.siblings.length < 2) return null;
  const go = (d: number) => onPick(node.message.parentId, node.siblings[node.index + d].id);
  return (
    <span className="inline-flex items-center gap-1 text-xs text-fg-muted">
      <button disabled={node.index === 0} onClick={() => go(-1)} aria-label={tr("Nhánh trước")}><ChevronLeft size={14} /></button>
      {node.index + 1}/{node.siblings.length}
      <button disabled={node.index === node.siblings.length - 1} onClick={() => go(1)} aria-label={tr("Nhánh sau")}><ChevronRight size={14} /></button>
    </span>
  );
}

function time(m: ThreadMessage): string {
  return m.createdAt ? new Date(Number(m.createdAt.seconds) * 1000).toLocaleTimeString(locale(), { hour: "2-digit", minute: "2-digit" }) : "";
}

function UserMessage({ node, disabled, onPick, onEdit }: { node: Node; disabled: boolean; onPick: (p: string, id: string) => void; onEdit: (m: ThreadMessage, t: string) => void }) {
  const [editing, setEditing] = useState(false);
  const [text, setText] = useState(node.message.text);
  if (editing) return (
    <div className="ml-auto max-w-[85%] space-y-2">
      <textarea className="input min-h-24" value={text} onChange={(e) => setText(e.target.value)} autoFocus />
      <div className="flex justify-end gap-2">
        <button className="btn-ghost" onClick={() => setEditing(false)}>{tr("Huỷ")}</button>
        <button className="btn-primary" disabled={!text.trim()} onClick={() => { setEditing(false); onEdit(node.message, text); }}>{tr("Gửi")}</button>
      </div>
    </div>
  );
  return (
    <div className="group flex flex-col items-end gap-1">
      <UserText text={node.message.text} />
      <div className="flex items-center gap-2 text-xs text-fg-subtle opacity-0 transition group-hover:opacity-100 touch-show">
        <span>{time(node.message)}</span>
        <SiblingNav node={node} onPick={onPick} />
        <CopyButton text={node.message.text} />
        <button className="hover:text-fg" disabled={disabled} onClick={() => { setText(node.message.text); setEditing(true); }} aria-label={tr("Sửa và gửi lại")}><Pencil size={14} /></button>
      </div>
    </div>
  );
}

/** The assistant side of a turn: who answered (model), what it did (reasoning, tools), the answer, and its usage. */
function AssistantShell({ model, when, children, footer }: { model: string; when?: string; children: React.ReactNode; footer?: React.ReactNode }) {
  return (
    <div className="flex gap-3">
      <div className="mt-0.5 flex h-8 w-8 shrink-0 items-center justify-center rounded-md border border-line bg-surface text-fg" aria-hidden><LogoMark size={18} /></div>
      <div className="min-w-0 flex-1">
        <div className="mb-1 flex items-center gap-2 text-xs text-fg-muted">
          <span className="font-semibold text-fg">Copilot</span>
          {model && <span className="mono rounded bg-surface-2 px-1.5 py-0.5">{model}</span>}
          {when && <span>{when}</span>}
        </div>
        {children}
        {footer}
      </div>
    </div>
  );
}

function UsageLine({ usage, tools, cost = 0n }: { usage: LiveUsage; tools: number; cost?: bigint }) {
  if (usage.calls === 0) return null;
  const parts = [
    tr("{i} vào · {o} ra", { i: compact(usage.input), o: compact(usage.output) }),
    usage.calls > 1 ? tr("{n} lần gọi model", { n: usage.calls }) : "",
    tools > 0 ? tr("{n} tool", { n: tools }) : "",
    seconds(usage.durationMs),
    cost > 0n ? money(cost) : "",
  ].filter(Boolean);
  return <span className="tabular-nums" title={tr("Token vào / ra của lượt này")}>{parts.join(" · ")}</span>;
}

function usageOf(r: RunInsight | undefined): LiveUsage {
  return r ? { calls: r.calls, input: Number(r.inputTokens), output: Number(r.outputTokens), lastInput: Number(r.lastInputTokens), durationMs: Number(r.durationMs), model: r.model }
    : { calls: 0, input: 0, output: 0, lastInput: 0, durationMs: 0, model: "" };
}

function AssistantMessage({ node, insight, question, disabled, onPick, onRegenerate }: {
  node: Node; insight?: RunInsight; question?: ThreadMessage; disabled: boolean; onPick: (p: string, id: string) => void; onRegenerate: (m: ThreadMessage, model?: string) => void;
}) {
  const models = useModels();
  const tools = (insight?.tools ?? []).map((t) => ({ callId: t.callId, tool: t.tool, args: t.argsJson, result: t.done ? t.resultJson : undefined, isError: t.isError, approval: t.approval }));
  return (
    <AssistantShell model={insight?.model ?? ""} when={time(node.message)}
      footer={
        <div className="group mt-2 flex flex-wrap items-center gap-x-3 gap-y-1 text-xs text-fg-subtle">
          <UsageLine usage={usageOf(insight)} tools={insight?.toolCalls ?? 0} cost={insight?.costMicros ?? 0n} />
          <span className="flex items-center gap-2">
            <SiblingNav node={node} onPick={onPick} />
            <CopyButton text={node.message.text} />
            {question && <span className="inline-flex items-center">
              <button className="hover:text-fg" disabled={disabled} onClick={() => onRegenerate(question)} aria-label={tr("Tạo lại")} title={tr("Tạo lại")}><RefreshCw size={14} /></button>
              {!disabled && <ModelMenu models={models} onPick={(m) => onRegenerate(question, m)} title={tr("Tạo lại với…")}
                trigger={<span className="flex px-0.5 hover:text-fg" aria-label={tr("Tạo lại với model khác")}><ChevronDown size={12} /></span>} />}
            </span>}
            <Feedback key={node.message.id} messageId={node.message.id} />
          </span>
        </div>
      }>
      <RunGraph nodes={(insight?.nodes ?? []).map((n) => ({ node: n.node, detail: n.detail, outcome: n.outcome || undefined, durationMs: Number(n.durationMs) }))}
        tools={tools} answering={false} status={insight?.status === "failed" ? "failed" : insight?.status === "suspended" ? "waiting" : "done"} />
      <Activity reasoning={insight?.reasoning ?? ""} tools={tools} />
      {node.message.text ? <Markdown text={node.message.text} cites={citesOf(tools)} /> : <div className="text-sm text-fg-subtle">{tr("(không có nội dung)")}</div>}
      <GeneratedFiles tools={tools} />
    </AssistantShell>
  );
}

function LiveAnswer({ live, onDecide }: { live: LiveRun; onDecide: (a: LiveApproval, ok: boolean, args?: string) => void }) {
  const thinking = live.status === "streaming" && !live.text && !!live.reasoning;
  return (
    <AssistantShell model={live.usage.model}
      footer={<div className="mt-2 text-xs text-fg-subtle"><UsageLine usage={live.usage} tools={live.tools.length} /></div>}>
      <RunGraph nodes={live.nodes} answering={!!live.text}
        tools={live.tools.map((t) => ({ ...t, approval: live.approvals.find((a) => a.callId === t.callId)?.state }))}
        status={live.status === "streaming" ? "running" : live.status === "waiting" ? "waiting" : live.status === "done" ? "done" : "failed"} />
      <Activity reasoning={live.reasoning} tools={live.tools} thinking={thinking} />
      {live.approvals.map((a) => <ApprovalCard key={a.approvalId} approval={a} onDecide={onDecide} />)}
      {live.text ? <Markdown text={live.text} cites={citesOf(live.tools)} /> : live.status === "streaming" && !thinking && <div className="h-4 w-2 animate-pulse bg-fg-muted" aria-label={tr("Đang trả lời")} />}
      <GeneratedFiles tools={live.tools} />
      {live.status === "stopped" && <div className="text-xs text-fg-subtle">{tr("Đã dừng.")}</div>}
      {live.status === "failed" && live.error && <ErrorCard code={live.error.code} message={live.error.message} />}
    </AssistantShell>
  );
}

function ApprovalCard({ approval, onDecide }: { approval: LiveApproval; onDecide: (a: LiveApproval, ok: boolean, args?: string) => void }) {
  const [editing, setEditing] = useState(false);
  const [args, setArgs] = useState(approval.argsJson);
  const locked = approval.state !== "pending";
  return (
    <div className={cx("my-2 rounded-xl border p-3", locked ? "border-line" : "border-amber-200 bg-amber-50")}>
      <div className="mb-1 text-sm font-medium">{locked ? (approval.state === "approved" ? tr("Đã duyệt") : tr("Đã từ chối")) : tr("Cần bạn duyệt")} · <span className="mono">{approval.tool}</span></div>
      {approval.rule && <div className="mb-2 text-xs text-fg-muted">{tr("Luật:")} {approval.rule}</div>}
      {editing && !locked ? <textarea className="input mono min-h-24 text-xs" value={args} onChange={(e) => setArgs(e.target.value)} />
        : <pre className="overflow-x-auto rounded bg-surface-2 p-2 text-xs mono">{approval.argsJson}</pre>}
      {!locked && <div className="mt-2 flex gap-2">
        <button className="btn-primary" onClick={() => onDecide(approval, true, editing && args !== approval.argsJson ? args : undefined)}><Check size={14} /> {tr("Duyệt")}</button>
        <button className="btn-danger" onClick={() => onDecide(approval, false)}>{tr("Từ chối")}</button>
        <button className="btn-ghost" onClick={() => setEditing(!editing)}>{editing ? tr("Huỷ sửa") : tr("Sửa")}</button>
      </div>}
    </div>
  );
}

function ErrorCard({ code, message }: { code: string; message: string }) {
  const hint = code === "PROVIDER_KEY_INVALID" ? tr("Key bị từ chối — kiểm tra lại key trong Admin Dashboard.") : code === "PROVIDER_NO_ELIGIBLE_MODEL" ? tr("Chưa có key model nào dùng được — thêm connection trong Admin Dashboard.") : code === "RATE_LIMITED" ? tr("Hết hạn mức — thử lại sau ít phút.") : "";
  return <div className="rounded-xl border border-rose-200 bg-rose-50 p-3 text-sm text-rose-700"><div className="font-medium">{code || tr("Lỗi")}</div><div>{message}</div>{hint && <div className="mt-1">{hint}</div>}</div>;
}

function CopyButton({ text }: { text: string }) {
  const [done, setDone] = useState(false);
  return <button className="hover:text-fg" onClick={() => void navigator.clipboard.writeText(text).then(() => { setDone(true); setTimeout(() => setDone(false), 1200); })} aria-label={tr("Sao chép")}>{done ? <Check size={14} /> : <Copy size={14} />}</button>;
}

function Composer({ threadId, workspaceId, busy, settling = false, view, autoPercent, model, onModel, onSend, onStop, large }: {
  threadId?: string; workspaceId: string; busy: boolean; settling?: boolean; view: ContextView | null; autoPercent: number; model: string; onModel: (m: string) => void; large?: boolean;
  onSend: (t: string, files: string[]) => void; onStop: () => void;
}) {
  const models = useModels();
  const key = `copilot.draft.${threadId ?? "new"}`;
  const [text, setText] = useState(() => stored(key));
  const files = useUploads(workspaceId);
  const picker = useRef<HTMLInputElement>(null);
  const area = useRef<HTMLTextAreaElement>(null);
  useEffect(() => store(key, text), [key, text]);
  // Grow with the text up to 12 lines, then scroll inside.
  useLayoutEffect(() => {
    const el = area.current;
    if (!el) return;
    el.style.height = "auto";
    el.style.height = `${Math.min(el.scrollHeight, 288)}px`;
    el.style.overflowY = el.scrollHeight > 288 ? "auto" : "hidden";
  }, [text]);
  const canSend = (text.trim() || files.ready.length > 0) && !files.pending && !busy && !settling;
  const submit = () => { if (!canSend) return; onSend(text.trim(), files.ready); setText(""); files.clear(); };
  const left = view && autoPercent > 0 ? Math.max(0, Math.round(autoPercent - (view.used * 100) / view.window)) : null;
  return (
    <div className={cx("mx-auto w-full max-w-3xl", large ? "px-0" : "px-4 pb-4")}>
      {files.uploads.length > 0 && (
        <div className="mb-2 flex flex-wrap gap-1.5">
          {files.uploads.map((u) => <FileChip key={u.key} file={u.file ?? { name: u.name }} busy={!u.file && !u.error} error={u.error} onRemove={() => files.remove(u.key)} />)}
        </div>
      )}
      <div className="composer-card p-2" onDragOver={(e) => e.preventDefault()} onDrop={(e) => { e.preventDefault(); files.add(e.dataTransfer.files); }}>
        <input ref={picker} type="file" multiple hidden onChange={(e) => { if (e.target.files) files.add(e.target.files); e.target.value = ""; }} />
        <textarea ref={area} className={cx("composer-input w-full resize-none bg-transparent px-3 pt-2 leading-6 outline-none", large ? "min-h-20" : "min-h-10")} rows={1}
          placeholder={tr("Hỏi Copilot… (/compact để tóm tắt)")} value={text} autoFocus={large}
          onChange={(e) => setText(e.target.value)} aria-label={tr("Tin nhắn")}
          onPaste={(e) => { if (e.clipboardData.files.length) { e.preventDefault(); files.add(e.clipboardData.files); } }}
          onKeyDown={(e) => { if (e.key === "Enter" && !e.shiftKey && !e.nativeEvent.isComposing) { e.preventDefault(); submit(); } if (e.key === "Escape" && busy) onStop(); }} />
        <div className="flex items-center gap-1 px-1 pt-1">
          <button className="grid size-9 place-items-center rounded-lg text-fg-muted hover:bg-surface-2 hover:text-fg" onClick={() => picker.current?.click()} aria-label={tr("Đính kèm tệp")} title={tr("Đính kèm tệp (hoặc kéo thả, dán ảnh)")}><Paperclip size={17} /></button>
          <ModelMenu up value={model} models={models} onPick={onModel} title={tr("Model cho lượt tiếp theo")} trigger={<ModelChip value={model} />} />
          <div className="flex-1" />
          {busy ? <button className="send-btn" onClick={onStop} aria-label={tr("Dừng")}><Square size={14} fill="currentColor" /></button>
            : <button className="send-btn" onClick={submit} disabled={!canSend} aria-label={tr("Gửi")}><ArrowUp size={18} /></button>}
        </div>
      </div>
      <div className="mt-1.5 flex flex-wrap justify-between gap-x-3 px-2 text-[11px] text-fg-subtle">
        <span>{tr("Enter gửi · Shift+Enter xuống dòng · Esc dừng")}</span>
        {view && <span className="tabular-nums">
          {tr("Context {p} · {u}/{w}", { p: percent(view.used, view.window), u: compact(view.used), w: compact(view.window) })}
          {left !== null && ` · ${left > 0 ? tr("còn {n}% trước khi tự tóm tắt", { n: left }) : tr("sẽ tự tóm tắt")}`}
        </span>}
      </div>
    </div>
  );
}
