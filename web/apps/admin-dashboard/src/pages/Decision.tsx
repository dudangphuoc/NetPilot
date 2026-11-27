import { useState } from "react";
import { useMutation } from "@tanstack/react-query";
import { api, errorMessage, DecisionKind } from "@copilot/client";
import { Card, ErrorBox, Field, PageHeader, t } from "@copilot/ui";
import { useWorkspaceId } from "@copilot/ui";

/** S-14: ask the decision model (TypeSafe) a typed question with the workspace's decision connection. */
export function Decision() {
  const ws = useWorkspaceId();
  const [state, setState] = useState(t("Khách báo ứng dụng lỗi 500 khi thanh toán, muốn hoàn tiền."));
  const [instructions, setInstructions] = useState(t("Bộ phận nào xử lý?"));
  const [kind, setKind] = useState(DecisionKind.CHOICE);
  const [options, setOptions] = useState(t("billing: Thanh toán, hoá đơn\ntechnical: Lỗi kỹ thuật"));
  const decide = useMutation({
    mutationFn: () => api.providers.decide({
      workspaceId: ws, state, deadlineMs: 5000,
      questions: [{ id: "q", kind, instructions, options: options.split("\n").filter(Boolean).map((l) => { const [k, ...d] = l.split(":"); return { key: k.trim(), description: d.join(":").trim() }; }) }],
    }),
  });
  const a = decide.data?.answers[0];
  return (
    <>
      <PageHeader title="Decision playground">{t("Câu hỏi có kiểu: choice (chọn một), score (mức theo thứ tự), noul (xác suất đúng của câu yes/no).")}</PageHeader>
      <div className="grid gap-4 lg:min-h-0 lg:flex-1 lg:grid-rows-[minmax(0,1fr)] lg:grid-cols-2">
        <Card fill>
          <div className="space-y-3">
            <Field label="State"><textarea className="input h-28" value={state} onChange={(e) => setState(e.target.value)} /></Field>
            <Field label={t("Loại")}><select className="input" value={kind} onChange={(e) => setKind(Number(e.target.value))}>
              <option value={DecisionKind.CHOICE}>choice</option><option value={DecisionKind.SCORE}>score</option><option value={DecisionKind.NOUL}>noul</option>
            </select></Field>
            <Field label={t("Câu hỏi")}><input className="input" value={instructions} onChange={(e) => setInstructions(e.target.value)} /></Field>
            <Field label={t("Lựa chọn / mức (mỗi dòng key: mô tả)")}><textarea className="input mono h-24 text-xs" value={options} onChange={(e) => setOptions(e.target.value)} /></Field>
            <button className="btn-primary" disabled={decide.isPending} onClick={() => decide.mutate()}>{t("Hỏi")}</button>
          </div>
        </Card>
        <Card fill title={t("Đáp án")}>
          <ErrorBox error={decide.error ? errorMessage(decide.error) : null} />
          {a && <div className="space-y-1 text-sm">
            <div>{t("Trả lời bởi")} <span className="mono">{decide.data!.decidedBy}</span> · {String(decide.data!.inputTokens)} token</div>
            {a.choice && <div className="text-lg font-semibold">{a.choice}</div>}
            {a.score !== undefined && <div className="text-lg font-semibold">score {a.score.toFixed(2)}</div>}
            {a.value !== undefined && <div className="text-lg font-semibold">{t("P(đúng)")} = {a.value.toFixed(2)}</div>}
            {a.confidence !== undefined && <div>confidence {a.confidence.toFixed(2)}</div>}
            {Object.entries(a.probabilities).map(([k, p]) => <div key={k} className="flex items-center gap-2"><span className="w-28 mono text-xs">{k}</span><div className="h-2 rounded bg-primary" style={{ width: `${p * 200}px` }} /><span className="text-xs">{p.toFixed(2)}</span></div>)}
          </div>}
        </Card>
      </div>
    </>
  );
}
