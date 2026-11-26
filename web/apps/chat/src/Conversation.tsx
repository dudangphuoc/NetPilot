import { useCallback, useEffect, useMemo, useRef, useState } from "react";
import { useQuery, useQueryClient } from "@tanstack/react-query";
import { useNavigate } from "@tanstack/react-router";
import { ArrowDown, Check, ChevronLeft, ChevronRight, Copy, Menu, Paperclip, Pencil, RefreshCw, Send, Square, Wrench } from "lucide-react";
import { FileChip, parseMessage, UserText, useUploads } from "./Attachments";
import { Feedback } from "./Feedback";
import { api, errorMessage, type ThreadMessage } from "@copilot/client";
import { cx, useWorkspaceId, t as tr } from "@copilot/ui";
import { Markdown } from "./Markdown";
import { branch } from "./tree";
import { useLiveRun, type LiveApproval, type LiveRun } from "./useLiveRun";

const ROOT = "00000000-0000-0000-0000-000000000000";

function stored(key: string, fallback = ""): string {
  try { return localStorage.getItem(key) ?? fallback; } catch { return fallback; }
}
function store(key: string, value: string) {
  try { if (value) localStorage.setItem(key, value); else localStorage.removeItem(key); } catch { /* private mode */ }
}

/** One conversation (or a new one when threadId is undefined): the chosen branch, the live run, the composer. */
export function Conversation({ threadId, onMenu }: { threadId?: string; onMenu: () => void }) {
  const ws = useWorkspaceId();
  const queries = useQueryClient();
  const navigate = useNavigate();
  const thread = useQuery({ queryKey: ["thread", threadId], queryFn: () => api.threads.getThread({ threadId: threadId! }), enabled: !!threadId });
  const [picked, setPicked] = useState<Record<string, string>>({});
  const [pending, setPending] = useState<{ anchor: string; text?: string } | null>(null);
  const [error, setError] = useState<string | null>(null);
  const settled = useCallback(() => {
    void queries.invalidateQueries({ queryKey: ["thread"] });
    void queries.invalidateQueries({ queryKey: ["threads"] });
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

  const send = async (raw: string, parentId?: string, extraFiles: string[] = []) => {
    setError(null);
    const parsed = parseMessage(raw);
    const fileIds = [...parsed.files.map((f) => f.id), ...extraFiles];
    const text = parsed.body.trim() || (fileIds.length ? tr("Xem tệp đính kèm.") : "");
    const parent = parentId ?? nodes.at(-1)?.message.id ?? "";
    setPending({ anchor: parent === ROOT ? "" : parent, text });
    if (parent) setPicked((p) => { const next = { ...p }; delete next[parent === ROOT ? "" : parent]; return next; });
    await start((signal) => api.chat.stream({ agent, workspaceId: ws, threadId: threadId ?? "", parentMessageId: parent, messages: [{ role: "user", text }], fileIds }, { signal }),
      (turn) => { if (!threadId) void navigate({ to: "/t/$threadId", params: { threadId: turn.threadId }, replace: true }); });
  };

  const regenerate = async (question: ThreadMessage) => {
    setError(null);
    setPending({ anchor: question.id });
    setPicked((p) => { const next = { ...p }; delete next[question.id]; return next; });
    await start((signal) => api.chat.regenerate({ threadId: threadId!, userMessageId: question.id }, { signal }), () => undefined);
  };

  // While a turn is live, the branch is cut at its anchor and the live exchange is drawn after it.
  const visible = pending && live ? cut(nodes, pending.anchor) : nodes;
  const done = live && (live.status === "done" || live.status === "stopped") && messages.some((m) => m.runId === live.runId);
  useEffect(() => { if (done) { setPending(null); clear(); } }, [done, clear]);

  return (
    <div className="flex h-full flex-col">
      <header className="flex items-center gap-2 border-b border-line px-4 py-2">
        <button className="btn-ghost px-2 md:hidden" onClick={onMenu} aria-label={tr("Hội thoại")}><Menu size={16} /></button>
        <div className="flex-1 truncate text-sm text-fg-muted">{thread.data?.thread?.title}</div>
      </header>
      <Messages
        nodes={visible} live={pending && live ? { ...live, question: pending.text } : null} busy={busy}
        onPick={(parent, id) => setPicked((p) => ({ ...p, [parent]: id }))}
        onEdit={(m, text) => void send(text, m.parentId || ROOT)}
        onRegenerate={(m) => void regenerate(m)}
        onDecide={(a, ok, args) => decide(a, ok, args).catch((e) => setError(errorMessage(e)))}
      />
      {(error || thread.error) && <div className="mx-auto w-full max-w-3xl px-4 pb-2 text-sm text-danger">{error ?? errorMessage(thread.error)}</div>}
      <Composer key={threadId ?? "new"} threadId={threadId} busy={busy} workspaceId={ws} onSend={(t, files) => void send(t, undefined, files)} onStop={() => void stop()} />
    </div>
  );
}

/** Branch shown before the live exchange: up to the anchor message; "" = new thread (nothing); "*" = all of it. */
function cut(nodes: ReturnType<typeof branch>, anchor: string) {
  if (anchor === "*") return nodes;
  if (!anchor) return [];
  const i = nodes.findIndex((n) => n.message.id === anchor);
  return i < 0 ? nodes : nodes.slice(0, i + 1);
}

function Messages({ nodes, live, busy, onPick, onEdit, onRegenerate, onDecide }: {
  nodes: ReturnType<typeof branch>; live: (LiveRun & { question?: string }) | null; busy: boolean;
  onPick: (parent: string, id: string) => void; onEdit: (m: ThreadMessage, text: string) => void; onRegenerate: (m: ThreadMessage) => void;
  onDecide: (a: LiveApproval, ok: boolean, args?: string) => void;
}) {
  const scroller = useRef<HTMLDivElement>(null);
  const [stuck, setStuck] = useState(true);
  useEffect(() => { if (stuck) scroller.current?.scrollTo({ top: scroller.current.scrollHeight }); }, [nodes, live, stuck]);
  const onScroll = () => { const el = scroller.current!; setStuck(el.scrollHeight - el.scrollTop - el.clientHeight < 80); };
  const empty = nodes.length === 0 && !live;
  return (
    <div className="relative flex-1 overflow-y-auto" ref={scroller} onScroll={onScroll}>
      <div className="mx-auto max-w-3xl space-y-5 px-4 py-6" aria-live="polite">
        {empty && <div className="pt-24 text-center text-2xl font-semibold text-fg-muted">{tr("Tôi có thể giúp gì?")}</div>}
        {nodes.map((n, i) => n.message.role === "user"
          ? <UserMessage key={n.message.id} node={n} disabled={busy} onPick={onPick} onEdit={onEdit} />
          : <AssistantMessage key={n.message.id} node={n} question={nodes[i - 1]?.message} disabled={busy} onPick={onPick} onRegenerate={onRegenerate} />)}
        {live && <>
          {live.question && <UserText text={live.question} />}
          <LiveAnswer live={live} onDecide={onDecide} />
        </>}
      </div>
      {!stuck && <button className="btn-ghost absolute bottom-3 left-1/2 -translate-x-1/2 rounded-full px-2" onClick={() => setStuck(true)} aria-label={tr("Về cuối")}><ArrowDown size={16} /></button>}
    </div>
  );
}

function SiblingNav({ node, onPick }: { node: ReturnType<typeof branch>[number]; onPick: (parent: string, id: string) => void }) {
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

function UserMessage({ node, disabled, onPick, onEdit }: { node: ReturnType<typeof branch>[number]; disabled: boolean; onPick: (p: string, id: string) => void; onEdit: (m: ThreadMessage, t: string) => void }) {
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
      <div className="flex items-center gap-2 opacity-0 transition group-hover:opacity-100 touch-show">
        <SiblingNav node={node} onPick={onPick} />
        <CopyButton text={node.message.text} />
        <button className="text-fg-subtle hover:text-fg" disabled={disabled} onClick={() => { setText(node.message.text); setEditing(true); }} aria-label={tr("Sửa và gửi lại")}><Pencil size={14} /></button>
      </div>
    </div>
  );
}

function AssistantMessage({ node, question, disabled, onPick, onRegenerate }: { node: ReturnType<typeof branch>[number]; question?: ThreadMessage; disabled: boolean; onPick: (p: string, id: string) => void; onRegenerate: (m: ThreadMessage) => void }) {
  return (
    <div className="group">
      {node.message.text ? <Markdown text={node.message.text} /> : <div className="text-sm text-fg-subtle">{tr("(không có nội dung)")}</div>}
      <div className="mt-1 flex items-center gap-2 opacity-0 transition group-hover:opacity-100 touch-show">
        <SiblingNav node={node} onPick={onPick} />
        <CopyButton text={node.message.text} />
        {question && <button className="text-fg-subtle hover:text-fg" disabled={disabled} onClick={() => onRegenerate(question)} aria-label={tr("Tạo lại")}><RefreshCw size={14} /></button>}
        <Feedback key={node.message.id} messageId={node.message.id} />
      </div>
    </div>
  );
}

function LiveAnswer({ live, onDecide }: { live: LiveRun; onDecide: (a: LiveApproval, ok: boolean, args?: string) => void }) {
  return (
    <div className="space-y-2">
      {live.reasoning && (
        <details className="rounded-lg border border-line px-3 py-1.5 text-sm text-fg-muted" open={live.status === "streaming" && !live.text}>
          <summary className="cursor-pointer select-none">{tr("Suy luận")}{live.status === "streaming" && !live.text ? "…" : ""}</summary>
          <div className="mt-1 max-h-64 overflow-y-auto whitespace-pre-wrap text-xs">{live.reasoning}</div>
        </details>
      )}
      {live.tools.map((t) => (
        <details key={t.callId} className="text-sm text-fg-muted">
          <summary className="cursor-pointer"><Wrench size={12} className="mr-1 inline" />{t.result === undefined ? tr("Đang dùng") : tr("Đã dùng")} <span className="mono">{t.tool}</span>{t.isError && <span className="text-danger"> {tr("· lỗi")}</span>}</summary>
          <pre className="mt-1 overflow-x-auto rounded bg-surface-2 p-2 text-xs mono">{t.args}{t.result !== undefined && `\n→ ${t.result}`}</pre>
        </details>
      ))}
      {live.approvals.map((a) => <ApprovalCard key={a.approvalId} approval={a} onDecide={onDecide} />)}
      {live.text ? <Markdown text={live.text} /> : live.status === "streaming" && <div className="h-4 w-2 animate-pulse bg-fg-muted" aria-label={tr("Đang trả lời")} />}
      {live.status === "stopped" && <div className="text-xs text-fg-subtle">{tr("Đã dừng.")}</div>}
      {live.status === "failed" && live.error && <ErrorCard code={live.error.code} message={live.error.message} />}
    </div>
  );
}

function ApprovalCard({ approval, onDecide }: { approval: LiveApproval; onDecide: (a: LiveApproval, ok: boolean, args?: string) => void }) {
  const [editing, setEditing] = useState(false);
  const [args, setArgs] = useState(approval.argsJson);
  const locked = approval.state !== "pending";
  return (
    <div className={cx("rounded-xl border p-3", locked ? "border-line" : "border-amber-200 bg-amber-50")}>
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
  const hint = code === "PROVIDER_KEY_INVALID" ? tr("Key bị từ chối — kiểm tra lại key trong DevTools.") : code === "PROVIDER_NO_ELIGIBLE_MODEL" ? tr("Chưa có key model nào dùng được — thêm connection trong DevTools.") : code === "RATE_LIMITED" ? tr("Hết hạn mức — thử lại sau ít phút.") : "";
  return <div className="rounded-xl border border-rose-200 bg-rose-50 p-3 text-sm text-rose-700"><div className="font-medium">{code || tr("Lỗi")}</div><div>{message}</div>{hint && <div className="mt-1">{hint}</div>}</div>;
}

function CopyButton({ text }: { text: string }) {
  const [done, setDone] = useState(false);
  return <button className="text-fg-subtle hover:text-fg" onClick={() => void navigator.clipboard.writeText(text).then(() => { setDone(true); setTimeout(() => setDone(false), 1200); })} aria-label={tr("Sao chép")}>{done ? <Check size={14} /> : <Copy size={14} />}</button>;
}

function Composer({ threadId, workspaceId, busy, onSend, onStop }: { threadId?: string; workspaceId: string; busy: boolean; onSend: (t: string, files: string[]) => void; onStop: () => void }) {
  const key = `copilot.draft.${threadId ?? "new"}`;
  const [text, setText] = useState(() => stored(key));
  const files = useUploads(workspaceId);
  const picker = useRef<HTMLInputElement>(null);
  useEffect(() => store(key, text), [key, text]);
  const canSend = (text.trim() || files.ready.length > 0) && !files.pending && !busy;
  const submit = () => { if (!canSend) return; onSend(text.trim(), files.ready); setText(""); files.clear(); };
  return (
    <div className="mx-auto w-full max-w-3xl px-4 pb-4">
      {files.uploads.length > 0 && (
        <div className="mb-2 flex flex-wrap gap-1.5">
          {files.uploads.map((u) => <FileChip key={u.key} file={u.file ?? { name: u.name }} busy={!u.file && !u.error} error={u.error} onRemove={() => files.remove(u.key)} />)}
        </div>
      )}
      <div className="flex items-end gap-2 rounded-2xl border border-line bg-surface p-2"
        onDragOver={(e) => e.preventDefault()} onDrop={(e) => { e.preventDefault(); files.add(e.dataTransfer.files); }}>
        <input ref={picker} type="file" multiple hidden onChange={(e) => { if (e.target.files) files.add(e.target.files); e.target.value = ""; }} />
        <button className="btn-ghost rounded-full px-2" onClick={() => picker.current?.click()} aria-label={tr("Đính kèm tệp")} title={tr("Đính kèm tệp (hoặc kéo thả, dán ảnh)")}><Paperclip size={16} /></button>
        <textarea className="max-h-48 min-h-10 flex-1 resize-none bg-transparent px-2 py-1.5 outline-none" rows={1} placeholder={tr("Nhập tin nhắn…")} value={text}
          onChange={(e) => setText(e.target.value)} aria-label={tr("Tin nhắn")}
          onPaste={(e) => { if (e.clipboardData.files.length) { e.preventDefault(); files.add(e.clipboardData.files); } }}
          onKeyDown={(e) => { if (e.key === "Enter" && !e.shiftKey && !e.nativeEvent.isComposing) { e.preventDefault(); submit(); } if (e.key === "Escape" && busy) onStop(); }} />
        {busy ? <button className="btn-ghost rounded-full px-2" onClick={onStop} aria-label={tr("Dừng")}><Square size={16} /></button>
          : <button className="btn-primary rounded-full px-2" onClick={submit} disabled={!canSend} aria-label={tr("Gửi")}><Send size={16} /></button>}
      </div>
      <div className="mt-1 text-center text-[11px] text-fg-subtle">{tr("Enter gửi · Shift+Enter xuống dòng · Esc dừng")}</div>
    </div>
  );
}
