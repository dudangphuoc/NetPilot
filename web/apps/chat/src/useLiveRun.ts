import { useCallback, useRef, useState } from "react";
import { api, errorMessage, type AgentEvent } from "@copilot/client";

export type LiveTool = { callId: string; tool: string; args: string; result?: string; isError?: boolean; clientSide?: boolean };
export type LiveApproval = { approvalId: string; callId: string; tool: string; argsJson: string; rule: string; state: "pending" | "approved" | "rejected"; decidedBy?: string };
export type LiveNode = { node: string; detail: string; outcome?: string; durationMs?: number };
export type LiveRun = {
  runId: string;
  text: string;
  reasoning: string;
  tools: LiveTool[];
  /** Run graph nodes so far (C-51): route, work, check. */
  nodes: LiveNode[];
  approvals: LiveApproval[];
  status: "streaming" | "waiting" | "done" | "failed" | "stopped";
  error?: { code: string; message: string };
  /** Model calls so far (StepFinished): tokens, time, the answering model. */
  usage: LiveUsage;
};
export type LiveUsage = { calls: number; input: number; output: number; lastInput: number; durationMs: number; model: string };
const NO_USAGE: LiveUsage = { calls: 0, input: 0, output: 0, lastInput: 0, durationMs: 0, model: "" };

type Turn = { runId: string; threadId: string; userMessageId: string };

/** One live run of the open conversation: starts a turn (Stream / Regenerate) or follows an existing run, folds
 * AgentEvents into a view model, reconnects with Resume(after_seq) when the network drops (the run keeps going on the
 * server), and continues after an approval. */
export function useLiveRun(onSettled: () => void) {
  const [live, setLive] = useState<LiveRun | null>(null);
  const lastSeq = useRef(0n);
  const abort = useRef<AbortController | null>(null);

  const apply = useCallback((e: AgentEvent) => {
    if (e.seq > 0n) lastSeq.current = e.seq;
    setLive((prev) => {
      if (!prev) return prev;
      const next: LiveRun = { ...prev, tools: [...prev.tools], approvals: [...prev.approvals], nodes: [...prev.nodes] };
      const k = e.kind;
      switch (k.case) {
        case "textDelta": next.text += k.value.delta; next.status = "streaming"; break;
        case "reasoningDelta": next.reasoning += k.value.delta; break;
        case "toolCallStart": next.tools.push({ callId: k.value.callId, tool: k.value.tool, args: "", clientSide: k.value.clientSide }); break;
        case "toolCallArgs": { const t = next.tools.find((x) => x.callId === k.value.callId); if (t) t.args += k.value.delta; break; }
        case "toolResult": { const t = next.tools.find((x) => x.callId === k.value.callId); if (t) { t.result = k.value.resultJson; t.isError = k.value.isError; } break; }
        case "approvalRequested":
          if (!next.approvals.some((a) => a.approvalId === k.value.approvalId))
            next.approvals.push({ approvalId: k.value.approvalId, callId: k.value.callId, tool: k.value.tool, argsJson: k.value.argsJson, rule: k.value.rule, state: "pending" });
          break;
        case "approvalResolved": { const a = next.approvals.find((x) => x.approvalId === k.value.approvalId); if (a) { a.state = k.value.state === "approved" ? "approved" : "rejected"; a.decidedBy = k.value.decidedBy; } break; }
        case "stepFinished":
          if (k.value.type === "model") next.usage = {
            calls: prev.usage.calls + 1, input: prev.usage.input + Number(k.value.inputTokens), output: prev.usage.output + Number(k.value.outputTokens),
            lastInput: Number(k.value.inputTokens), durationMs: prev.usage.durationMs + Number(k.value.durationMs), model: k.value.model || prev.usage.model,
          };
          break;
        case "nodeEntered": next.nodes.push({ node: k.value.node, detail: k.value.detail }); break;
        case "nodeExited": {
          const i = next.nodes.map((n) => n.node === k.value.node && n.outcome === undefined).lastIndexOf(true);
          if (i >= 0) next.nodes[i] = { ...next.nodes[i], outcome: k.value.outcome, durationMs: Number(k.value.durationMs) };
          break;
        }
        case "runSuspended": next.status = "waiting"; break;
        case "runFinished": next.status = "done"; break;
        case "runError": next.status = k.value.code === "RUN_CANCELLED" ? "stopped" : "failed"; next.error = { code: k.value.code, message: k.value.message }; break;
      }
      return next;
    });
  }, []);

  /** Reads a stream of events; on a network error retries Resume from the last seq (5 tries, backoff). */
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
        if (attempt === 5) { setLive((p) => p && { ...p, status: "failed", error: { code: "NETWORK", message: errorMessage(err) } }); break; }
        await new Promise((r) => setTimeout(r, 500 * 2 ** attempt));
      }
    }
    setLive((p) => (p && p.status === "streaming" ? { ...p, status: "done" } : p));
    onSettled();
  }, [apply, onSettled]);

  const begin = (runId: string) => {
    lastSeq.current = 0n;
    setLive({ runId, text: "", reasoning: "", tools: [], nodes: [], approvals: [], status: "streaming", usage: NO_USAGE });
  };

  /** New turn or regenerate: the first item carries the ids; the rest are events. */
  const start = useCallback(async (open: (signal: AbortSignal) => AsyncIterable<{ turn?: Turn; event?: AgentEvent }>, onTurn: (t: Turn) => void) => {
    const controller = new AbortController();
    abort.current = controller;
    setLive({ runId: "", text: "", reasoning: "", tools: [], nodes: [], approvals: [], status: "streaming", usage: NO_USAGE });
    lastSeq.current = 0n;
    try {
      const iterator = open(controller.signal)[Symbol.asyncIterator]();
      const first = await iterator.next();
      if (first.done || !first.value.turn) throw new Error("no turn");
      const turn = first.value.turn;
      onTurn(turn);
      setLive((p) => p && { ...p, runId: turn.runId });
      await pump(turn.runId, { [Symbol.asyncIterator]: () => iterator });
    } catch (err) {
      if (!controller.signal.aborted) setLive((p) => ({ ...(p ?? { runId: "", text: "", reasoning: "", tools: [], nodes: [], approvals: [], usage: NO_USAGE }), status: "failed", error: { code: "", message: errorMessage(err) } }));
      onSettled();
    }
  }, [pump, onSettled]);

  /** Follow a run already on the server (reopened conversation, after an approval). */
  const follow = useCallback((runId: string, fromScratch: boolean) => {
    if (fromScratch) begin(runId);
    else setLive((p) => p && { ...p, status: "streaming" });
    void pump(runId, null);
  }, [pump]);

  const stop = useCallback(async () => {
    const runId = live?.runId;
    if (!runId) { abort.current?.abort(); return; }
    try { await api.chat.cancel({ runId }); } catch { /* already ended */ }
  }, [live?.runId]);

  const decide = useCallback(async (approval: LiveApproval, approve: boolean, argsOverride?: string) => {
    await api.runs.decideApproval({ approvalId: approval.approvalId, approve, argsJsonOverride: argsOverride ?? "" });
    setLive((p) => p && { ...p, approvals: p.approvals.map((a) => a.approvalId === approval.approvalId ? { ...a, state: approve ? "approved" : "rejected" } : a) });
    if (live?.runId) follow(live.runId, false);
  }, [follow, live?.runId]);

  const clear = useCallback(() => { abort.current?.abort(); setLive(null); }, []);

  return { live, start, follow, stop, decide, clear };
}
