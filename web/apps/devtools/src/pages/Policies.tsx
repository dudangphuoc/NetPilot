import { useEffect, useState } from "react";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { api, errorMessage } from "@copilot/client";
import { Card, ErrorBox, Field, PageHeader, t } from "@copilot/ui";
import { useWorkspaceId } from "@copilot/ui";

const sample = `apiVersion: governance.toolkit/v1
name: workspace-policy
default_action: allow
rules:
  - name: no-delete
    condition: "tool_name == 'ticket_delete'"
    action: deny
    priority: 100
`;

/** S-10: policy pack editor (AgentGovernance YAML, C-13) + dry run. */
export function Policies() {
  const ws = useWorkspaceId();
  const queries = useQueryClient();
  const gov = useQuery({ queryKey: ["governance", ws], queryFn: () => api.governance.getGovernance({ workspaceId: ws }) });
  const [yaml, setYaml] = useState("");
  useEffect(() => { if (gov.data) setYaml(gov.data.policyYaml || sample); }, [gov.data]);
  const save = useMutation({ mutationFn: () => api.governance.setPolicy({ workspaceId: ws, yaml }), onSuccess: () => queries.invalidateQueries({ queryKey: ["governance", ws] }) });
  const [probe, setProbe] = useState({ tool: "ticket_close", sideEffect: true, agent: "", argumentsJson: "{}" });
  const evaluate = useMutation({ mutationFn: () => api.governance.evaluatePolicy({ workspaceId: ws, ...probe }) });
  return (
    <>
      <PageHeader title="Policies">{t("Không khớp luật nào: tool side effect cần duyệt (trừ khi default là deny). Bằng priority: luật chặt hơn thắng.")}</PageHeader>
      <div className="grid min-h-0 flex-1 gap-4 lg:grid-rows-[minmax(0,1fr)] lg:grid-cols-[minmax(0,1fr)_360px]">
        <Card fill title={`Policy pack${gov.data?.policyVersion ? ` · v${gov.data.policyVersion}` : t(" · chưa có (mặc định)")}`}>
          <ErrorBox error={save.error ? errorMessage(save.error) : null} />
          <textarea className="input mono min-h-64 flex-1 text-xs" value={yaml} onChange={(e) => setYaml(e.target.value)} spellCheck={false} />
          <button className="btn-primary mt-2 self-start" disabled={save.isPending} onClick={() => save.mutate()}>{t("Lưu version mới")}</button>
        </Card>
        <Card fill title={t("Thử luật (theo bản đã lưu)")}>
          <div className="space-y-2">
            <Field label="Tool"><input className="input mono" value={probe.tool} onChange={(e) => setProbe({ ...probe, tool: e.target.value })} /></Field>
            <Field label="Agent"><input className="input mono" value={probe.agent} onChange={(e) => setProbe({ ...probe, agent: e.target.value })} /></Field>
            <Field label={t("Tham số (JSON)")}><textarea className="input mono h-20 text-xs" value={probe.argumentsJson} onChange={(e) => setProbe({ ...probe, argumentsJson: e.target.value })} /></Field>
            <label className="flex items-center gap-2 text-sm"><input type="checkbox" checked={probe.sideEffect} onChange={(e) => setProbe({ ...probe, sideEffect: e.target.checked })} /> side effect</label>
            <button className="btn-ghost" onClick={() => evaluate.mutate()}>{t("Đánh giá")}</button>
            <ErrorBox error={evaluate.error ? errorMessage(evaluate.error) : null} />
            {evaluate.data && <div className="rounded-md bg-surface-2 p-2 text-sm"><b>{evaluate.data.action}</b> {t("· luật")} <span className="mono">{evaluate.data.rule}</span></div>}
          </div>
        </Card>
      </div>
    </>
  );
}
