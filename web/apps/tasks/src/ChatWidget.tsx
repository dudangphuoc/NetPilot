import { useCallback, useEffect, useMemo, useRef, useState } from "react";
import { useQuery, useQueryClient } from "@tanstack/react-query";
import { Code, ConnectError } from "@connectrpc/connect";
import { Check, MessageSquare, PanelRightClose, Send, Square, X } from "lucide-react";
import { api, errorMessage, type ThreadMessage } from "@copilot/client";
import { cx, ErrorBox, t, useWorkspaceId } from "@copilot/ui";
import { Markdown } from "./Markdown";
import { readStored, threadKey, writeStored } from "./taskData";
import { useTaskChat, type ChatLive } from "./useTaskChat";

type TaskRef = { id: string; key: string; title: string; status: string; description: string; version: number };
const OPEN_KEY = "copilot.tasks.chat.open";
const CONTEXT_BLOCK = /^\[Task context\][\s\S]*?\[\/Task context\]\n\n/;

function contextBlock(task: TaskRef): string {
  const description = task.description.length > 2000 ? `${task.description.slice(0, 2000)}…` : task.description;
  return `[Task context]\nKey: ${task.key}\nTitle: ${task.title}\nStatus: ${task.status}\nDescription:\n${description || "(empty)"}\n[/Task context]\n\n`;
}

function initiallyOpen(): boolean {
  const stored = readStored(OPEN_KEY);
  if (stored) return stored === "1";
  return typeof window !== "undefined" && window.matchMedia("(min-width: 1280px)").matches;
}

function contextKey(itemId: string): string {
  return `copilot.tasks.context.${itemId}`;
}

function lineage(messages: ThreadMessage[]): ThreadMessage[] {
  if (messages.length === 0) return [];
  const byId = new Map(messages.map((m) => [m.id, m]));
  const latest = [...messages].sort((a, b) => Number((a.createdAt?.seconds ?? 0n) - (b.createdAt?.seconds ?? 0n))).at(-1)!;
  const path: ThreadMessage[] = [];
  for (let m: ThreadMessage | undefined = latest; m && path.length < messages.length; m = byId.get(m.parentId)) path.unshift(m);
  return path;
}

function lost(e: unknown): boolean {
  const code = ConnectError.from(e).code;
  return code === Code.NotFound || code === Code.PermissionDenied;
}

function useResumeRun(ws: string, threadId: string, follow: (runId: string) => void) {
  const resumed = useRef("");
  useEffect(() => {
    if (!threadId || resumed.current === threadId) return;
    resumed.current = threadId;
    void api.runs.listRuns({ workspaceId: ws, limit: 50 }).then((r) => {
      const open = r.runs.find((x) => x.threadId === threadId && (x.status === "running" || x.status === "suspended"));
      if (open) follow(open.id);
    }).catch(() => undefined);
  }, [threadId, ws, follow]);
  return resumed;
}

export function ChatWidget({ task }: { task: TaskRef }) {
  const ws = useWorkspaceId();
  const queries = useQueryClient();
  const [open, setOpen] = useState(initiallyOpen);
  const [threadId, setThreadId] = useState(() => readStored(threadKey(task.id)));
  const thread = useQuery({ queryKey: ["task-thread", threadId], queryFn: () => api.threads.getThread({ threadId }), enabled: !!threadId, retry: false });
  const settled = useCallback(() => void queries.invalidateQueries({ queryKey: ["task-thread"] }), [queries]);
  const { live, start, follow, stop, decide, clear } = useTaskChat(settled);
  const messages = useMemo(() => lineage(thread.data?.messages ?? []), [thread.data]);
  const resumed = useResumeRun(ws, threadId, follow);

  useEffect(() => {
    if (thread.error && lost(thread.error)) { writeStored(threadKey(task.id), ""); setThreadId(""); }
  }, [thread.error, task.id]);
  const landed = !!live && (live.status === "done" || live.status === "stopped") && messages.some((m) => m.runId === live.runId);
  useEffect(() => { if (landed) clear(); }, [landed, clear]);

  const toggle = (next: boolean) => { setOpen(next); writeStored(OPEN_KEY, next ? "1" : "0"); };
  const send = async (text: string) => {
    const marker = `${threadId}:${task.version}`;
    const inject = !threadId || readStored(contextKey(task.id)) !== marker;
    const body = inject ? contextBlock(task) + text : text;
    const contextJson = JSON.stringify({ task: { id: task.id, key: task.key, title: task.title } });
    await start(text, (signal) => api.chat.stream({ workspaceId: ws, threadId, messages: [{ role: "user", text: body }], contextJson }, { signal }),
      (turn) => {
        if (inject) writeStored(contextKey(task.id), `${turn.threadId}:${task.version}`);
        if (turn.threadId !== threadId) { resumed.current = turn.threadId; writeStored(threadKey(task.id), turn.threadId); setThreadId(turn.threadId); }
      });
  };

  if (!open) return (
    <button className="fixed bottom-4 right-4 z-20 flex items-center gap-2 rounded-full border border-line bg-surface px-4 py-2 text-sm shadow-lg hover:bg-surface-2" onClick={() => toggle(true)}>
      <MessageSquare size={16} />{t("Hỏi Copilot")}
    </button>
  );
  return (
    <aside className="fixed inset-0 z-30 flex flex-col border-l border-line bg-surface md:left-auto md:w-96 md:shadow-xl xl:static xl:z-auto xl:shrink-0 xl:shadow-none" aria-label={t("Chat về task")}>
      <div className="flex items-center gap-2 border-b border-line px-3 py-2">
        <MessageSquare size={16} className="text-primary" />
        <div className="min-w-0 flex-1 truncate text-sm font-medium">{t("Chat về {key}", { key: task.key })}</div>
        <button className="btn-ghost px-2" onClick={() => toggle(false)} aria-label={t("Thu gọn")}><PanelRightClose size={16} /></button>
      </div>
      <Transcript messages={messages} live={live} loading={thread.isLoading && !!threadId} onDecide={decide} />
      <Composer busy={live?.status === "streaming" || live?.status === "waiting"} onSend={send} onStop={stop} />
    </aside>
  );
}

export type BotProject = { id: string; key: string; name: string };

function botKey(projectId: string): string {
  return `copilot.tasks.bot.${projectId}`;
}

export function BotChat({ project }: { project: BotProject }) {
  const ws = useWorkspaceId();
  const queries = useQueryClient();
  const [threadId, setThreadId] = useState(() => readStored(botKey(project.id)));
  const thread = useQuery({ queryKey: ["task-thread", threadId], queryFn: () => api.threads.getThread({ threadId }), enabled: !!threadId, retry: false });
  const settled = useCallback(() => void queries.invalidateQueries({ queryKey: ["task-thread"] }), [queries]);
  const { live, start, follow, stop, decide, clear } = useTaskChat(settled);
  const messages = useMemo(() => lineage(thread.data?.messages ?? []), [thread.data]);
  const resumed = useResumeRun(ws, threadId, follow);
  useEffect(() => {
    if (thread.error && lost(thread.error)) { writeStored(botKey(project.id), ""); setThreadId(""); }
  }, [thread.error, project.id]);
  const landed = !!live && (live.status === "done" || live.status === "stopped") && messages.some((m) => m.runId === live.runId);
  useEffect(() => { if (landed) clear(); }, [landed, clear]);
  const send = async (text: string) => {
    const contextJson = JSON.stringify({ project: { id: project.id, key: project.key, name: project.name } });
    await start(text, (signal) => api.chat.stream({ workspaceId: ws, threadId, messages: [{ role: "user", text }], contextJson }, { signal }),
      (turn) => {
        if (turn.threadId !== threadId) { resumed.current = turn.threadId; writeStored(botKey(project.id), turn.threadId); setThreadId(turn.threadId); }
      });
  };
  const reset = () => { clear(); writeStored(botKey(project.id), ""); setThreadId(""); };
  return (
    <section className="flex h-[36rem] flex-col rounded-xl border border-line bg-surface" aria-label={t("Chat với BOT")}>
      <div className="flex items-center gap-2 border-b border-line px-3 py-2">
        <MessageSquare size={16} className="text-primary" />
        <div className="min-w-0 flex-1 truncate text-sm font-medium">{t("Chat với BOT của {key}", { key: project.key })}</div>
        {threadId && <button className="btn-ghost px-2 text-xs" onClick={reset}>{t("Cuộc trò chuyện mới")}</button>}
      </div>
      <Transcript messages={messages} live={live} loading={thread.isLoading && !!threadId} onDecide={decide}
        hint={t("Giao việc cho BOT, ví dụ: liệt kê task quá hạn và đề xuất người làm.")} />
      <Composer busy={live?.status === "streaming" || live?.status === "waiting"} onSend={send} onStop={stop} />
    </section>
  );
}

function Transcript({ messages, live, loading, onDecide, hint }: { messages: ThreadMessage[]; live: ChatLive | null; loading: boolean; onDecide: (a: ChatLive["approvals"][number], approve: boolean) => Promise<void>; hint?: string }) {
  const end = useRef<HTMLDivElement>(null);
  useEffect(() => { end.current?.scrollIntoView({ block: "end" }); }, [messages.length, live?.text.length]);
  return (
    <div className="flex-1 space-y-3 overflow-y-auto p-3">
      {loading && <div className="text-xs text-fg-subtle">{t("Đang tải…")}</div>}
      {!loading && messages.length === 0 && !live && <div className="text-sm text-fg-subtle">{hint ?? t("Hỏi về task này, ví dụ: tóm tắt task này.")}</div>}
      {messages.map((m) => <Bubble key={m.id} role={m.role} text={m.text} />)}
      {live && (
        <>
          {live.question && <Bubble role="user" text={live.question} />}
          {live.tools.length > 0 && <div className="flex flex-wrap gap-1">{live.tools.map((x) => <span key={x.callId} className={cx("badge", x.isError ? "bg-rose-100 text-rose-700" : x.done ? "bg-emerald-100 text-emerald-700" : "bg-sky-100 text-sky-700")}>{x.tool}</span>)}</div>}
          {live.approvals.filter((a) => a.state === "pending").map((a) => <Approval key={a.approvalId} approval={a} onDecide={onDecide} />)}
          {live.text ? <Bubble role="assistant" text={live.text} /> : live.status === "streaming" && <div className="text-xs text-fg-subtle">{t("Đang trả lời…")}</div>}
          <ErrorBox error={live.status === "failed" ? live.error ?? t("Lỗi") : null} />
        </>
      )}
      <div ref={end} />
    </div>
  );
}

function Bubble({ role, text }: { role: string; text: string }) {
  return role === "user"
    ? <div className="ml-8 whitespace-pre-wrap rounded-lg bg-surface-2 px-3 py-2 text-sm">{text.replace(CONTEXT_BLOCK, "")}</div>
    : <div className="mr-2"><Markdown text={text} /></div>;
}

function Approval({ approval, onDecide }: { approval: ChatLive["approvals"][number]; onDecide: (a: ChatLive["approvals"][number], approve: boolean) => Promise<void> }) {
  const [error, setError] = useState<string | null>(null);
  const act = (approve: boolean) => onDecide(approval, approve).catch((e) => setError(errorMessage(e)));
  return (
    <div className="rounded-lg border border-line p-2 text-xs">
      <div className="mb-1 font-medium">{t("Cần duyệt tool {tool}", { tool: approval.tool })}</div>
      <pre className="mb-2 max-h-40 overflow-auto rounded bg-surface-2 p-2 mono">{approval.argsJson}</pre>
      <ErrorBox error={error} />
      <div className="flex justify-end gap-2">
        <button className="btn-ghost" onClick={() => void act(false)}><X size={14} />{t("Từ chối")}</button>
        <button className="btn-primary" onClick={() => void act(true)}><Check size={14} />{t("Đồng ý")}</button>
      </div>
    </div>
  );
}

function Composer({ busy, onSend, onStop }: { busy: boolean; onSend: (text: string) => Promise<void>; onStop: () => Promise<void> }) {
  const [text, setText] = useState("");
  const submit = () => { const v = text.trim(); if (!v || busy) return; setText(""); void onSend(v); };
  return (
    <form className="flex items-end gap-2 border-t border-line p-2" onSubmit={(e) => { e.preventDefault(); submit(); }}>
      <textarea className="input max-h-40 min-h-10 flex-1 resize-none" rows={2} value={text} placeholder={t("Nhắn cho Copilot…")}
        onChange={(e) => setText(e.target.value)} onKeyDown={(e) => { if (e.key === "Enter" && !e.shiftKey && !e.nativeEvent.isComposing) { e.preventDefault(); submit(); } }} />
      {busy
        ? <button type="button" className="btn-ghost px-2" onClick={() => void onStop()} aria-label={t("Dừng")}><Square size={16} /></button>
        : <button className="btn-primary px-2" disabled={!text.trim()} aria-label={t("Gửi")}><Send size={16} /></button>}
    </form>
  );
}
