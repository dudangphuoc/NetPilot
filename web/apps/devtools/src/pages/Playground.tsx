import { useEffect, useRef, useState } from "react";
import { useQuery } from "@tanstack/react-query";
import { Link } from "@tanstack/react-router";
import { api, errorMessage, type AgentEvent } from "@copilot/client";
import { Card, ErrorBox, Field, PageHeader, t } from "@copilot/ui";
import { useWorkspaceId } from "@copilot/ui";

type Line = { role: "user" | "assistant" | "event"; text: string };

/** S-12: chat with an agent (published, a version, or @draft) through the real chat channel; events on the right. */
export function Playground() {
  const ws = useWorkspaceId();
  const agents = useQuery({ queryKey: ["agents", ws], queryFn: () => api.agents.listAgents({ workspaceId: ws }) });
  const [agent, setAgent] = useState("hello");
  const [env, setEnv] = useState("dev");
  const [text, setText] = useState("");
  const [lines, setLines] = useState<Line[]>([]);
  const [events, setEvents] = useState<AgentEvent[]>([]);
  const [thread, setThread] = useState("");
  const [runId, setRunId] = useState("");
  const [error, setError] = useState<string | null>(null);
  const [busy, setBusy] = useState(false);
  const scroller = useRef<HTMLDivElement>(null);
  useEffect(() => { scroller.current?.scrollTo({ top: scroller.current.scrollHeight }); }, [lines]);
  const abort = useRef<AbortController | null>(null);
  const send = async () => {
    if (!text.trim()) return;
    setBusy(true); setError(null);
    setLines((l) => [...l, { role: "user", text }, { role: "assistant", text: "" }]);
    setText("");
    abort.current = new AbortController();
    try {
      for await (const r of api.chat.stream({ agent, workspaceId: ws, threadId: thread, messages: [{ role: "user", text }], environment: env }, { signal: abort.current.signal })) {
        if (r.turn) { setThread(r.turn.threadId); setRunId(r.turn.runId); continue; }
        const e = r.event; if (!e) continue;
        setEvents((x) => [...x, e]);
        if (e.kind.case === "textDelta") { const d = e.kind.value.delta; setLines((l) => { const c = [...l]; c[c.length - 1] = { role: "assistant", text: c[c.length - 1].text + d }; return c; }); }
        if (e.kind.case === "runError") setError(`${e.kind.value.code}: ${e.kind.value.message}`);
        if (e.kind.case === "approvalRequested") { const tool = e.kind.value.tool; setLines((l) => [...l, { role: "event", text: t("⏸ chờ duyệt {tool} — duyệt ở trang Duyệt", { tool }) }]); }
      }
    } catch (e) { setError(errorMessage(e)); } finally { setBusy(false); }
  };
  const options = [...new Set([...(agents.data?.runtime ?? []).map((a) => a.key), ...(agents.data?.agents ?? []).flatMap((a) => [a.key, ...(a.draftVersion ? [`${a.key}@draft`] : [])])])];
  return (
    <>
      <PageHeader title="Playground" actions={<button className="btn-ghost" onClick={() => { setLines([]); setEvents([]); setThread(""); setRunId(""); }}>{t("Hội thoại mới")}</button>}>
        {t("Chạy qua kênh chat thật (BYOK, governance, lưu run).")} {runId && <Link to="/sessions/$runId" params={{ runId }} className="text-primary">{t("Mở run →")}</Link>}
      </PageHeader>
      <div className="grid min-h-0 flex-1 gap-4 lg:grid-cols-[minmax(0,1fr)_340px] lg:grid-rows-[minmax(0,1fr)]">
        <Card fill>
          <div className="mb-3 flex shrink-0 flex-wrap items-end gap-3">
            <Field label="Agent"><select className="input w-64" value={agent} onChange={(e) => setAgent(e.target.value)}>{[...new Set(options)].map((o) => <option key={o}>{o}</option>)}</select></Field>
            <Field label={t("Môi trường")}><select className="input w-32" value={env} onChange={(e) => setEnv(e.target.value)}><option value="dev">dev</option><option value="prod">prod</option></select></Field>
          </div>
          <div ref={scroller} className="min-h-0 flex-1 space-y-2 overflow-y-auto rounded-lg border border-line bg-bg/40 p-3">
            {lines.length === 0 && <div className="flex h-full items-center justify-center text-sm text-fg-subtle">{t("Gửi một tin nhắn để chạy agent.")}</div>}
            {lines.map((l, i) => <div key={i} className={l.role === "user" ? "ml-auto max-w-[80%] rounded-lg bg-primary/15 px-3 py-2" : l.role === "event" ? "text-xs text-warning" : "max-w-[90%] whitespace-pre-wrap rounded-lg bg-surface-2 px-3 py-2"}>{l.text || (busy ? "…" : "")}</div>)}
          </div>
          <div className="mt-3 shrink-0">
            <ErrorBox error={error} />
            <div className="flex gap-2">
              <input className="input" value={text} onChange={(e) => setText(e.target.value)} onKeyDown={(e) => e.key === "Enter" && !busy && send()} placeholder={t("Nhắn cho agent…")} />
              {busy ? <button className="btn-ghost" onClick={() => abort.current?.abort()}>{t("Dừng xem")}</button> : <button className="btn-primary" onClick={send}>{t("Gửi")}</button>}
            </div>
          </div>
        </Card>
        <Card fill title={t("Sự kiện ({n})", { n: events.length })}>
          {events.length === 0 ? <div className="flex h-full items-center justify-center text-sm text-fg-subtle">{t("Chưa có sự kiện.")}</div> : (
            <ol className="space-y-0.5 text-xs mono">
              {events.filter((e) => e.kind.case !== "textDelta" && e.kind.case !== "reasoningDelta").map((e) => <li key={String(e.seq)}><span className="text-fg-subtle">#{String(e.seq)}</span> {e.kind.case}</li>)}
            </ol>
          )}
        </Card>
      </div>
    </>
  );
}
