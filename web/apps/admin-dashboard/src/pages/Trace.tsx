import { useState } from "react";
import { useNavigate } from "@tanstack/react-router";
import { api, errorMessage, type RunEventRecord } from "@copilot/client";
import { Badge, Json, useWorkspaceId, t as tr } from "@copilot/ui";

type ToolSpan = { callId: string; tool: string; args: string; result?: string; isError?: boolean; ms?: number; approval?: string };
type Step = { step: number; kind: string; model?: string; inTok?: number; outTok?: number; ms?: number; tools: ToolSpan[] };

const parse = (e: RunEventRecord) => { try { return JSON.parse(e.payloadJson); } catch { return {}; } };

/** Groups a run's event log into steps: each model call (model, tokens, latency) and the tool calls it produced
 * (args, result, duration, approval) — the trace of S-15. */
export function traceOf(events: RunEventRecord[]): Step[] {
  const steps: Step[] = [];
  const started = new Map<string, number>();
  for (const e of events) {
    const p = parse(e);
    const at = e.at ? Number(e.at.seconds) * 1000 + e.at.nanos / 1e6 : 0;
    const last = steps.at(-1);
    if (e.type === "StepStarted" && p.kind === "model") steps.push({ step: p.step, kind: "model", tools: [] });
    else if (e.type === "StepFinished" && last) Object.assign(last, { model: p.model, inTok: p.input_tokens, outTok: p.output_tokens, ms: p.duration_ms });
    else if (e.type === "ToolCallStarted" && last) { last.tools.push({ callId: p.call_id, tool: p.tool, args: "" }); started.set(p.call_id, at); }
    else if (e.type === "ToolCallArguments") { const t = find(steps, p.call_id); if (t) t.args = p.args_json ?? ""; }
    else if (e.type === "ApprovalRequested") { const t = find(steps, p.call_id); if (t) t.approval = tr("chờ duyệt ({rule})", { rule: p.rule }); }
    else if (e.type === "ApprovalResolved") { const t = steps.flatMap((s) => s.tools).find((x) => x.approval); if (t) t.approval = tr("{state} bởi {who}", { state: p.state, who: p.decided_by ?? "?" }); }
    else if (e.type === "ToolCallCompleted") {
      const t = find(steps, p.call_id);
      if (t) Object.assign(t, { result: p.result_json, isError: p.is_error, ms: started.has(p.call_id) ? at - started.get(p.call_id)! : undefined });
    }
  }
  return steps;
}

const find = (steps: Step[], callId: string) => steps.flatMap((s) => s.tools).find((t) => t.callId === callId);
const secs = (ms?: number) => (ms === undefined ? "" : ms < 1000 ? `${Math.round(ms)} ms` : `${(ms / 1000).toFixed(1)} s`);

export function Trace({ events, runId, finished }: { events: RunEventRecord[]; runId: string; finished: boolean }) {
  const steps = traceOf(events);
  const ws = useWorkspaceId();
  const navigate = useNavigate();
  const [error, setError] = useState<string | null>(null);
  const replay = async (step: number) => {
    if (!confirm(tr("Chạy lại từ bước {step} bằng model, prompt và tool hiện tại? Run gốc giữ nguyên.", { step }))) return;
    try { const r = await api.runs.replayRun({ workspaceId: ws, runId, fromStep: step }); void navigate({ to: "/sessions/$runId", params: { runId: r.runId } }); }
    catch (e) { setError(errorMessage(e)); }
  };
  if (steps.length === 0) return <div className="text-sm text-fg-subtle">{tr("Chưa có bước nào.")}</div>;
  const total = steps.reduce((n, s) => n + (s.ms ?? 0), 0);
  return (
    <ol className="space-y-2 text-sm">
      {error && <li className="text-xs text-danger">{error}</li>}
      {steps.map((s) => (
        <li key={s.step} className="rounded-md border border-line p-2">
          <div className="flex flex-wrap items-center gap-2">
            <Badge tone="sky">{tr("bước {n}", { n: s.step })}</Badge>
            <span className="mono text-xs">{s.model || "model"}</span>
            {s.inTok !== undefined && <span className="text-xs text-fg-muted">{s.inTok} → {s.outTok} token</span>}
            <span className="ml-auto text-xs text-fg-subtle">{secs(s.ms)}</span>
            {finished && <button className="btn-ghost px-1.5 py-0 text-xs" onClick={() => void replay(s.step)} title={tr("Replay từ bước này")}>↻</button>}
          </div>
          {s.ms !== undefined && total > 0 && <div className="mt-1 h-1 rounded bg-sky-500/60" style={{ width: `${Math.max(2, (s.ms / total) * 100)}%` }} />}
          {s.tools.map((t) => (
            <details key={t.callId} className="ml-4 mt-1 border-l border-line pl-2">
              <summary className="cursor-pointer text-xs">
                <span className="mono">{t.tool}</span> {t.isError ? <Badge tone="rose">{tr("lỗi")}</Badge> : t.result !== undefined ? <Badge tone="emerald">{tr("xong")}</Badge> : <Badge tone="amber">{tr("đang chạy")}</Badge>}
                {t.approval && <span className="ml-1 text-amber-600">· {t.approval}</span>} <span className="text-fg-subtle">{secs(t.ms)}</span>
              </summary>
              <div className="mt-1 space-y-1"><div className="text-xs text-fg-muted">{tr("Tham số")}</div><Json value={t.args || "{}"} />
                {t.result !== undefined && <><div className="text-xs text-fg-muted">{tr("Kết quả")}</div><Json value={t.result} /></>}</div>
            </details>
          ))}
        </li>
      ))}
    </ol>
  );
}
