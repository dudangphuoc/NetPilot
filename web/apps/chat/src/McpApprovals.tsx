import { useState } from "react";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { Check, Plug, X } from "lucide-react";
import { api, errorMessage, type Approval } from "@copilot/client";
import { t as tr } from "@copilot/ui";

/** MCP-03: tool calls from Claude Code, Codex… (MCP sessions, C-37) that wait for the user's approval, as floating
 * cards over Chat; the app's call continues as soon as one is decided. */
export function McpApprovals() {
  const queries = useQueryClient();
  const list = useQuery({ queryKey: ["mcp-approvals"], queryFn: () => api.runs.listApprovals({ workspaceId: "" }), refetchInterval: 3000 });
  const decide = useMutation({
    mutationFn: (x: { id: string; approve: boolean }) => api.runs.decideApproval({ approvalId: x.id, approve: x.approve }),
    onSettled: () => queries.invalidateQueries({ queryKey: ["mcp-approvals"] }),
  });
  const items = list.data?.approvals ?? [];
  if (items.length === 0) return null;
  return (
    <div className="fixed bottom-4 right-4 z-40 flex w-[min(24rem,calc(100vw-2rem))] flex-col gap-2" role="region" aria-label={tr("Yêu cầu duyệt từ app khác")}>
      {items.map((a) => <Card key={a.id} approval={a} busy={decide.isPending} onDecide={(approve) => decide.mutate({ id: a.id, approve })} />)}
      {decide.error && <div className="rounded-lg bg-rose-500/10 px-3 py-2 text-xs text-rose-600">{errorMessage(decide.error)}</div>}
    </div>
  );
}

function Card({ approval: a, busy, onDecide }: { approval: Approval; busy: boolean; onDecide: (approve: boolean) => void }) {
  const [open, setOpen] = useState(false);
  const app = a.agent.startsWith("mcp:") ? a.agent.slice(4) : a.agent;
  return (
    <div className="rounded-xl border border-amber-500/40 bg-surface p-3 shadow-xl">
      <div className="flex items-center gap-2 text-sm font-medium">
        <span className="grid size-7 place-items-center rounded-lg bg-amber-500/15 text-amber-600"><Plug size={14} /></span>
        <span className="min-w-0 flex-1 truncate">{tr("{app} muốn chạy", { app })} <span className="mono">{a.tool}</span></span>
      </div>
      {a.rule && <div className="mt-1 text-xs text-fg-muted">{tr("Luật:")} {a.rule}</div>}
      <button className="mt-1 text-xs text-fg-muted underline-offset-2 hover:underline" onClick={() => setOpen(!open)}>{open ? tr("Ẩn tham số") : tr("Xem tham số")}</button>
      {open && <pre className="mt-1 max-h-40 overflow-auto rounded-lg bg-surface-2 p-2 text-xs mono">{a.argsJson}</pre>}
      <div className="mt-2 flex gap-2">
        <button className="btn-primary" disabled={busy} onClick={() => onDecide(true)}><Check size={14} /> {tr("Duyệt")}</button>
        <button className="btn-danger" disabled={busy} onClick={() => onDecide(false)}><X size={14} /> {tr("Từ chối")}</button>
      </div>
    </div>
  );
}
