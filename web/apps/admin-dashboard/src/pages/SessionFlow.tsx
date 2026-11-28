import type { RunEventRecord } from "@copilot/client";
import { t } from "@copilot/ui";
import { serviceOf } from "./serviceOf";

type Lane = "user" | "copilot" | "model" | "tools" | "approval";
type Hop = { from: Lane; to: Lane; label: string; detail?: string; error?: boolean; seq: number; ms?: number };
const lanes: { key: Lane; label: () => string }[] = [
  { key: "user", label: () => t("Người dùng") }, { key: "copilot", label: () => "Copilot" }, { key: "model", label: () => "Model" },
  { key: "tools", label: () => t("Tool / dịch vụ") }, { key: "approval", label: () => t("Người duyệt") },
];
const x = (l: Lane) => 70 + lanes.findIndex((a) => a.key === l) * 150;
const parse = (e: RunEventRecord) => { try { return JSON.parse(e.payloadJson); } catch { return {}; } };

/** A run as a sequence diagram (live while it streams): who sends what to whom — the question, each model call with
 * its tokens, each tool call to the service behind it, approvals, the answer. */
export function SessionFlow({ events }: { events: RunEventRecord[] }) {
  const hops = hopsOf(events);
  const height = 60 + hops.length * 34;
  return (
    <div>
      <svg viewBox={`0 0 ${x("approval") + 80} ${height}`} className="h-auto w-full" preserveAspectRatio="xMidYMin meet" role="img" aria-label="session flow">
        <defs><marker id="arrow" viewBox="0 0 8 8" refX="7" refY="4" markerWidth="7" markerHeight="7" orient="auto"><path d="M0,0 L8,4 L0,8 z" fill="currentColor" /></marker></defs>
        {lanes.map((l) => (
          <g key={l.key}>
            <text x={x(l.key)} y={18} textAnchor="middle" fontSize={12} fontWeight={600} className="fill-fg">{l.label()}</text>
            <line x1={x(l.key)} y1={28} x2={x(l.key)} y2={height - 8} stroke="currentColor" strokeDasharray="3 4" className="text-line" />
          </g>
        ))}
        {hops.map((h, i) => {
          const y = 48 + i * 34, x1 = x(h.from), x2 = x(h.to), mid = (x1 + x2) / 2;
          return (
            <g key={i} className={h.error ? "text-danger" : h.to === "copilot" ? "text-emerald-500" : "text-sky-500"}>
              {x1 === x2
                ? <path d={`M${x1},${y - 8} C${x1 + 34},${y - 14} ${x1 + 34},${y + 10} ${x1 + 4},${y + 6}`} fill="none" stroke="currentColor" strokeWidth={1.5} markerEnd="url(#arrow)" />
                : <line x1={x1} y1={y} x2={x2 + (x2 > x1 ? -4 : 4)} y2={y} stroke="currentColor" strokeWidth={1.5} markerEnd="url(#arrow)" />}
              <text x={x1 === x2 ? x1 + 40 : mid} y={y - 5} textAnchor={x1 === x2 ? "start" : "middle"} fontSize={11} className="fill-fg">{h.label}</text>
              {h.detail && <text x={mid} y={y + 12} textAnchor="middle" fontSize={9.5} className="fill-fg-muted">{h.detail.length > 46 ? h.detail.slice(0, 45) + "…" : h.detail}</text>}
            </g>
          );
        })}
      </svg>
    </div>
  );
}

function hopsOf(events: RunEventRecord[]): Hop[] {
  const hops: Hop[] = [];
  const tools = new Map<string, string>();
  for (const e of events) {
    const p = parse(e), seq = Number(e.seq);
    switch (e.type) {
      case "RunStarted": hops.push({ from: "user", to: "copilot", label: t("câu hỏi"), detail: p.agent, seq }); break;
      case "StepStarted": if (p.kind === "model" || p.kind === "agent") hops.push({ from: "copilot", to: "model", label: t("gọi model (bước {n})", { n: p.step }), seq }); break;
      case "StepFinished": hops.push({ from: "model", to: "copilot", label: p.model || "model", detail: t("{i} → {o} token · {s}s", { i: p.input_tokens, o: p.output_tokens, s: (p.duration_ms / 1000).toFixed(1) }), seq }); break;
      case "ToolCallStarted": tools.set(p.call_id, p.tool); hops.push({ from: "copilot", to: "tools", label: p.tool, detail: serviceOf(p.tool).label, seq }); break;
      case "ToolCallCompleted": hops.push({ from: "tools", to: "copilot", label: p.is_error ? t("lỗi") : t("kết quả"), detail: String(p.result_json ?? "").slice(0, 60), error: p.is_error, seq }); break;
      case "ApprovalRequested": hops.push({ from: "copilot", to: "approval", label: t("xin duyệt {tool}", { tool: p.tool }), detail: p.rule, seq }); break;
      case "ApprovalResolved": hops.push({ from: "approval", to: "copilot", label: p.approved ? t("đã duyệt") : t("từ chối"), detail: p.decided_by, error: !p.approved, seq }); break;
      case "NodeExited":
        if (p.node === "route") hops.push({ from: "copilot", to: "copilot", label: t("phân tích câu hỏi → {x}", { x: p.outcome === "chat" ? t("không cần tool") : p.outcome }), seq });
        if (p.node === "check") hops.push({ from: "copilot", to: "model", label: t("yêu cầu lại: phải gọi tool"), detail: p.outcome, error: !String(p.outcome).includes("tool called"), seq });
        break;
      case "RunFinished": hops.push({ from: "copilot", to: "user", label: t("trả lời"), detail: t("{i} → {o} token", { i: p.input_tokens, o: p.output_tokens }), seq }); break;
      case "RunFailed": hops.push({ from: "copilot", to: "user", label: p.code, detail: p.message, error: true, seq }); break;
      case "RunSuspended": hops.push({ from: "copilot", to: "user", label: t("tạm dừng"), detail: p.reason, seq }); break;
    }
  }
  return hops;
}
