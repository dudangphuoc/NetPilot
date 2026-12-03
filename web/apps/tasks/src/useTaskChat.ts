import { useCallback, useRef, useState } from "react";
import { api, errorMessage, type AgentEvent, type ChatTurn } from "@copilot/client";

export type ChatApproval = { approvalId: string; tool: string; argsJson: string; state: "pending" | "approved" | "rejected" };
export type ChatTool = { callId: string; tool: string; done: boolean; isError: boolean };
export type ChatLive = { runId: string; question: string; text: string; tools: ChatTool[]; approvals: ChatApproval[]; status: "streaming" | "waiting" | "done" | "failed" | "stopped"; error?: string };

function step(prev: ChatLive, e: AgentEvent): ChatLive {
  const next: ChatLive = { ...prev, tools: [...prev.tools], approvals: [...prev.approvals] };
  const k = e.kind;
  switch (k.case) {
    case "textDelta": next.text += k.value.delta; next.status = "streaming"; break;
    case "toolCallStart": next.tools.push({ callId: k.value.callId, tool: k.value.tool, done: false, isError: false }); break;
    case "toolResult": next.tools = next.tools.map((t) => (t.callId === k.value.callId ? { ...t, done: true, isError: k.value.isError } : t)); break;
    case "approvalRequested":
      if (!next.approvals.some((a) => a.approvalId === k.value.approvalId)) next.approvals.push({ approvalId: k.value.approvalId, tool: k.value.tool, argsJson: k.value.argsJson, state: "pending" });
      break;
    case "approvalResolved": next.approvals = next.approvals.map((a) => (a.approvalId === k.value.approvalId ? { ...a, state: k.value.state === "approved" ? "approved" : "rejected" } : a)); break;
    case "runSuspended": next.status = "waiting"; break;
    case "runFinished": next.status = "done"; break;
    case "runError": next.status = k.value.code === "RUN_CANCELLED" ? "stopped" : "failed"; next.error = k.value.message || k.value.code; break;
  }
  return next;
}

export function useTaskChat(onSettled: () => void) {
  const [live, setLive] = useState<ChatLive | null>(null);
  const lastSeq = useRef(0n);
  const abort = useRef<AbortController | null>(null);

  const apply = useCallback((e: AgentEvent) => {
    if (e.seq > 0n) lastSeq.current = e.seq;
    setLive((prev) => (prev ? step(prev, e) : prev));
  }, []);

  const pump = useCallback(async (runId: string, first: AsyncIterable<{ event?: AgentEvent }> | null) => {
    let source = first;
    for (let attempt = 0; attempt < 6; attempt++) {
      const controller = new AbortController();
      abort.current = controller;
      try {
        const stream = source ?? api.chat.resume({ runId, afterSeq: lastSeq.current }, { signal: controller.signal });
        source = null;
        for await (const item of stream) if (item.event) apply(item.event);
        break;
      } catch (err) {
        if (controller.signal.aborted) return;
        if (attempt === 5) { setLive((p) => p && { ...p, status: "failed", error: errorMessage(err) }); break; }
        await new Promise((r) => setTimeout(r, 500 * 2 ** attempt));
      }
    }
    setLive((p) => (p && p.status === "streaming" ? { ...p, status: "done" } : p));
    onSettled();
  }, [apply, onSettled]);

  const start = useCallback(async (question: string, open: (signal: AbortSignal) => AsyncIterable<{ turn?: ChatTurn; event?: AgentEvent }>, onTurn: (t: ChatTurn) => void) => {
    const controller = new AbortController();
    abort.current = controller;
    lastSeq.current = 0n;
    setLive({ runId: "", question, text: "", tools: [], approvals: [], status: "streaming" });
    try {
      const iterator = open(controller.signal)[Symbol.asyncIterator]();
      const first = await iterator.next();
      if (first.done || !first.value.turn) throw new Error("no turn");
      const turn = first.value.turn;
      onTurn(turn);
      setLive((p) => p && { ...p, runId: turn.runId });
      await pump(turn.runId, { [Symbol.asyncIterator]: () => iterator });
    } catch (err) {
      if (!controller.signal.aborted) setLive((p) => p && { ...p, status: "failed", error: errorMessage(err) });
      onSettled();
    }
  }, [pump, onSettled]);

  const follow = useCallback((runId: string) => {
    abort.current?.abort();
    lastSeq.current = 0n;
    setLive({ runId, question: "", text: "", tools: [], approvals: [], status: "streaming" });
    void pump(runId, null);
  }, [pump]);

  const stop = useCallback(async () => {
    const runId = live?.runId;
    if (!runId) { abort.current?.abort(); return; }
    try { await api.chat.cancel({ runId }); } catch { return; }
  }, [live?.runId]);

  const decide = useCallback(async (approval: ChatApproval, approve: boolean) => {
    await api.runs.decideApproval({ approvalId: approval.approvalId, approve, argsJsonOverride: "" });
    setLive((p) => p && { ...p, status: "streaming", approvals: p.approvals.map((a) => (a.approvalId === approval.approvalId ? { ...a, state: approve ? "approved" : "rejected" } : a)) });
    if (live?.runId) void pump(live.runId, null);
  }, [pump, live?.runId]);

  const clear = useCallback(() => { abort.current?.abort(); setLive(null); }, []);

  return { live, start, follow, stop, decide, clear };
}
