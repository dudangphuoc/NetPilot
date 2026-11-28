import { Check, Compass, Loader2, MessageSquare, RotateCcw, ShieldCheck, Wrench, X } from "lucide-react";
import { cx, t as tr } from "@copilot/ui";

export type GraphNode = { node: string; detail: string; outcome?: string; durationMs?: number };
export type GraphTool = { tool: string; result?: string; isError?: boolean; approval?: string };
type State = "todo" | "active" | "done" | "warn" | "error";
type Step = { key: string; icon: React.ReactNode; label: string; note: string; state: State; ms?: number };

/** The turn's run graph (C-51) as the user sees it, in the order it ran: Route → Check (the model skipped a required tool
 * and was asked again) → Tools → Approval → Answer. Built from node events live and from the stored turn after a reload; a turn without
 * node events (agents other than the dynamic expert) shows tools and answer only. */
export function RunGraph({ nodes, tools, status, answering }: {
  nodes: GraphNode[]; tools: GraphTool[]; status: "running" | "waiting" | "done" | "failed"; answering: boolean;
}) {
  const steps = stepsOf(nodes, tools, status, answering);
  if (steps.length < 2) return null;
  const current = steps.find((s) => s.state === "active") ?? steps.find((s) => s.key === "check") ?? steps.find((s) => s.state === "warn" || s.state === "error")
    ?? steps.find((s) => s.key === "work") ?? steps[0];
  return (
    <div className="mb-2 rounded-lg border border-line bg-surface/60 px-3 py-2" role="group" aria-label={tr("Tiến trình xử lý")}>
      <ol className="flex flex-wrap items-center gap-y-1.5 text-xs">
        {steps.map((s, i) => (
          <li key={s.key} className="flex items-center">
            {i > 0 && <span aria-hidden className={cx("mx-1.5 h-px w-4 sm:w-6", s.state === "todo" ? "bg-line" : "bg-fg-subtle")} />}
            <span className={cx("inline-flex items-center gap-1.5 rounded-md border px-2 py-1",
              s.state === "active" ? "border-accent/60 bg-accent/10 text-fg" : s.state === "done" ? "border-line text-fg"
                : s.state === "warn" ? "border-warning/50 text-warning" : s.state === "error" ? "border-danger/50 text-danger" : "border-dashed border-line text-fg-subtle")}>
              {s.state === "active" ? <Loader2 size={12} className="animate-spin" /> : s.icon}
              <span className="font-medium">{s.label}</span>
              {!!s.ms && s.state !== "active" && <span className="text-fg-subtle">{seconds(s.ms)}</span>}
            </span>
          </li>
        ))}
      </ol>
      <p className="mt-1.5 text-xs text-fg-muted">{current.note}</p>
    </div>
  );
}

function stepsOf(nodes: GraphNode[], tools: GraphTool[], status: string, answering: boolean): Step[] {
  const route = nodes.find((n) => n.node === "route");
  const work = [...nodes].reverse().find((n) => n.node === "work");
  const check = nodes.find((n) => n.node === "check");
  const used = tools.filter((t) => t.tool !== "tool_search" && t.tool !== "tool_load");
  const finished = status === "done" || status === "failed";
  const steps: Step[] = [];
  if (route) {
    const chat = route.outcome === "chat";
    steps.push({ key: "route", icon: <Compass size={12} />, label: tr("Phân tích câu hỏi"), ms: route.durationMs, state: route.outcome === undefined ? "active" : "done",
      note: route.outcome === undefined ? tr("Đang xác định câu hỏi cần công cụ nào…")
        : chat ? tr("Không cần công cụ — trả lời trực tiếp.") : tr("Cần công cụ: {list}.", { list: route.outcome }) });
  }
  if (check) {
    const ok = check.outcome?.includes("tool called");
    steps.push({ key: "check", icon: ok ? <RotateCcw size={12} /> : <X size={12} />, label: tr("Kiểm tra công cụ"), ms: check.durationMs,
      state: check.outcome === undefined ? "active" : ok ? "done" : "warn",
      note: check.outcome === undefined ? tr("Model trả lời mà không dùng công cụ cần thiết — yêu cầu làm lại…")
        : ok ? tr("Model bỏ qua công cụ ở lần đầu; đã yêu cầu lại và lần này có gọi.") : tr("Đã yêu cầu lại nhưng model vẫn không gọi công cụ — câu trả lời có thể không chính xác.") });
  }
  if (used.length > 0 || (route && route.outcome !== "chat")) {
    const running = used.some((t) => t.result === undefined) || (!!work && work.outcome === undefined && used.length === 0 && !answering);
    const failed = used.filter((t) => t.isError).length;
    steps.push({ key: "work", icon: <Wrench size={12} />, label: used.length ? tr("Công cụ ({n})", { n: used.length }) : tr("Công cụ"),
      state: running ? "active" : used.length === 0 ? (finished ? "warn" : "todo") : failed ? "warn" : "done",
      note: used.length === 0 ? (finished ? tr("Model không gọi công cụ nào.") : tr("Đang chọn và gọi công cụ…"))
        : `${[...new Set(used.map((t) => t.tool))].join(", ")}${failed ? tr(" — {n} lỗi", { n: failed }) : ""}` });
  }
  const approvals = tools.filter((t) => t.approval);
  if (approvals.length) {
    const pending = approvals.some((t) => t.approval === "pending");
    const rejected = approvals.some((t) => t.approval === "rejected");
    steps.push({ key: "approval", icon: <ShieldCheck size={12} />, label: tr("Duyệt"), state: pending ? "active" : rejected ? "warn" : "done",
      note: pending ? tr("Đang chờ bạn duyệt hành động.") : rejected ? tr("Bạn đã từ chối một hành động.") : tr("Hành động đã được duyệt.") });
  }
  steps.push({ key: "answer", icon: status === "failed" ? <X size={12} /> : finished ? <Check size={12} /> : <MessageSquare size={12} />, label: tr("Trả lời"),
    ms: work?.durationMs, state: status === "failed" ? "error" : finished ? "done" : answering ? "active" : "todo",
    note: status === "failed" ? tr("Lượt chạy gặp lỗi.") : finished ? tr("Đã trả lời.") : answering ? tr("Đang viết câu trả lời…") : tr("Chờ các bước trước.") });
  return steps;
}

function seconds(ms: number) { return ms < 1000 ? `${ms} ms` : `${(ms / 1000).toFixed(1)} s`; }
