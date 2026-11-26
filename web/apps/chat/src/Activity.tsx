import { Brain, Check, ChevronRight, Loader2, Wrench, X } from "lucide-react";
import { cx, t as tr } from "@copilot/ui";

export type ActivityTool = { callId: string; tool: string; args: string; result?: string; isError?: boolean; approval?: string };

/** What a turn did before its answer: the reasoning (collapsed once the answer starts) and each tool call with its
 * arguments and result. Same view live and after reload, so nothing disappears when the turn ends. */
export function Activity({ reasoning, tools, thinking }: { reasoning: string; tools: ActivityTool[]; thinking?: boolean }) {
  if (!reasoning && tools.length === 0) return null;
  return (
    <div className="mb-2 space-y-1.5">
      {reasoning && (
        <details className="group/r rounded-lg border border-line bg-surface text-sm" open={thinking}>
          <summary className="flex cursor-pointer select-none items-center gap-2 px-3 py-1.5 text-fg-muted">
            <ChevronRight size={14} className="transition group-open/r:rotate-90" />
            <Brain size={14} />
            <span>{thinking ? tr("Đang suy luận…") : tr("Suy luận")}</span>
            <span className="ml-auto text-xs text-fg-subtle">{tr("{n} ký tự", { n: reasoning.length.toLocaleString() })}</span>
          </summary>
          <div className="max-h-72 overflow-y-auto border-t border-line px-3 py-2 text-xs leading-relaxed whitespace-pre-wrap text-fg-muted">{reasoning}</div>
        </details>
      )}
      {tools.map((t) => <ToolRow key={t.callId} tool={t} />)}
    </div>
  );
}

function ToolRow({ tool }: { tool: ActivityTool }) {
  const running = tool.result === undefined;
  const icon = running ? <Loader2 size={13} className="animate-spin" /> : tool.isError ? <X size={13} className="text-danger" /> : <Check size={13} className="text-success" />;
  return (
    <details className="group/t rounded-lg border border-line bg-surface text-sm">
      <summary className="flex cursor-pointer select-none items-center gap-2 px-3 py-1.5 text-fg-muted">
        <ChevronRight size={14} className="transition group-open/t:rotate-90" />
        <Wrench size={13} />
        <span className="mono text-fg">{tool.tool}</span>
        {tool.approval && <span className={cx("badge", tool.approval === "approved" ? "bg-emerald-100 text-emerald-700" : tool.approval === "rejected" ? "bg-rose-100 text-rose-700" : "bg-amber-100 text-amber-700")}>
          {tool.approval === "approved" ? tr("Đã duyệt") : tool.approval === "rejected" ? tr("Đã từ chối") : tr("Chờ duyệt")}</span>}
        <span className="ml-auto">{icon}</span>
      </summary>
      <div className="space-y-2 border-t border-line px-3 py-2">
        <Block label={tr("Tham số")} text={tool.args || "{}"} />
        {!running && <Block label={tool.isError ? tr("Lỗi") : tr("Kết quả")} text={tool.result ?? ""} />}
      </div>
    </details>
  );
}

function Block({ label, text }: { label: string; text: string }) {
  return (
    <div>
      <div className="mb-0.5 text-[11px] font-medium uppercase tracking-wide text-fg-subtle">{label}</div>
      <pre className="max-h-56 overflow-auto rounded bg-surface-2 p-2 text-xs mono whitespace-pre-wrap">{pretty(text)}</pre>
    </div>
  );
}

function pretty(text: string): string {
  try { return JSON.stringify(JSON.parse(text), null, 2); } catch { return text; }
}
