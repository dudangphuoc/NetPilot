import { useState } from "react";
import { useMutation, useQueryClient } from "@tanstack/react-query";
import { api, errorMessage, type Approval } from "@copilot/client";
import { ErrorBox, Json, t } from "@copilot/ui";

/** One pending approval: arguments editable, approve / reject (audited by the server). */
export function ApprovalCard({ approval }: { approval: Approval }) {
  const [editing, setEditing] = useState(false);
  const [args, setArgs] = useState(approval.argsJson);
  const queries = useQueryClient();
  const decide = useMutation({
    mutationFn: (approve: boolean) => api.runs.decideApproval({ approvalId: approval.id, approve, argsJsonOverride: approve && editing && args !== approval.argsJson ? args : "" }),
    onSettled: () => queries.invalidateQueries(),
  });
  return (
    <div className="rounded-md border border-line p-3">
      <div className="mb-2 flex flex-wrap items-center gap-2 text-sm">
        <span className="font-medium mono">{approval.tool}</span>
        <span className="badge bg-surface-2 text-fg-muted">{t("luật:")} {approval.rule || "—"}</span>
        <span className="text-xs text-fg-subtle mono">run {approval.runId.slice(0, 8)}</span>
      </div>
      {editing ? <textarea className="input mono h-32 text-xs" value={args} onChange={(e) => setArgs(e.target.value)} /> : <Json value={approval.argsJson} />}
      <ErrorBox error={decide.error ? errorMessage(decide.error) : null} />
      <div className="mt-2 flex gap-2">
        <button className="btn-primary" disabled={decide.isPending} onClick={() => decide.mutate(true)}>{editing ? t("Duyệt với tham số đã sửa") : t("Duyệt")}</button>
        <button className="btn-danger" disabled={decide.isPending} onClick={() => decide.mutate(false)}>{t("Từ chối")}</button>
        <button className="btn-ghost" onClick={() => setEditing(!editing)}>{editing ? t("Huỷ sửa") : t("Sửa tham số")}</button>
      </div>
    </div>
  );
}
