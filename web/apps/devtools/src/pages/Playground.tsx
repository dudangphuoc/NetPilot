import { useRef, useState } from "react";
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
  const [text, setText] = useState("");
  const [lines, setLines] = useState<Line[]>([]);
  const [events, setEvents] = useState<AgentEvent[]>([]);
  const [thread, setThread] = useState("");
  const [runId, setRunId] = useState("");
  const [error, setError] = useState<string | null>(null);
  const [busy, setBusy] = useState(false);
  const abort = useRef<AbortController | null>(null);
  const send = async () => {
    if (!text.trim()) return;
    setBusy(true); setError(null);
    setLines((l) => [...l, { role: "user", text }, { role: "assistant", text: "" }]);
    setText("");
    abort.current = new AbortController();
    try {
      for await (const r of api.chat.stream({ agent, workspaceId: ws, threadId: thread, messages: [{ role: "user", text }] }, { signal: abort.current.signal })) {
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
      <div className="grid gap-4 lg:grid-cols-[1fr_340px]">
        <Card>
          <Field label="Agent"><select className="input mb-3 max-w-64" value={agent} onChange={(e) => setAgent(e.target.value)}>{[...new Set(options)].map((o) => <option key={o}>{o}</option>)}</select></Field>
          <div className="mb-3 min-h-64 space-y-2">
            {lines.map((l, i) => <div key={i} className={l.role === "user" ? "ml-auto max-w-[80%] rounded-lg bg-primary/15 px-3 py-2" : l.role === "event" ? "text-xs text-warning" : "max-w-[90%] whitespace-pre-wrap rounded-lg bg-surface-2 px-3 py-2"}>{l.text || (busy ? "…" : "")}</div>)}
          </div>
          <ErrorBox error={error} />
          <div className="flex gap-2">
            <input className="input" value={text} onChange={(e) => setText(e.target.value)} onKeyDown={(e) => e.key === "Enter" && !busy && send()} placeholder={t("Nhắn cho agent…")} />
            {busy ? <button className="btn-ghost" onClick={() => abort.current?.abort()}>{t("Dừng xem")}</button> : <button className="btn-primary" onClick={send}>{t("Gửi")}</button>}
          </div>
        </Card>
        <Card title={t("Sự kiện ({n})", { n: events.length })}>
          <ol className="max-h-[60vh] space-y-0.5 overflow-y-auto text-xs mono">
            {events.filter((e) => e.kind.case !== "textDelta").map((e) => <li key={String(e.seq)}>#{String(e.seq)} {e.kind.case}</li>)}
          </ol>
        </Card>
      </div>
    </>
  );
}
