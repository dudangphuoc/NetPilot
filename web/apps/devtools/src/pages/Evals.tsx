import { useState } from "react";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { api, errorMessage, type EvalCase, type Feedback } from "@copilot/client";
import { Badge, Card, Empty, ErrorBox, Field, PageHeader, RelTime, Sheet, Skeleton, Tabs, t } from "@copilot/ui";
import { useWorkspaceId } from "@copilot/ui";

type Draft = { id: string; name: string; agent: string; input: string; contains: string; notContains: string; tools: string; sourceMessageId: string };
const blank: Draft = { id: "", name: "", agent: "auto", input: "", contains: "", notContains: "", tools: "", sourceMessageId: "" };
const lines = (s: string) => s.split("\n").map((x) => x.trim()).filter(Boolean);

/** S-13 Evals (1.10): 👎 from the Chatbox → case; cases with deterministic criteria; suite runs on the live model. */
export function Evals() {
  const [tab, setTab] = useState<"runs" | "cases" | "feedback">("runs");
  const [draft, setDraft] = useState<Draft | null>(null);
  return (
    <>
      <PageHeader title="Evals">{t("Bộ case có tiêu chí xác định, chạy trên model thật; 👎 trong Chatbox thành case.")}</PageHeader>
      <Tabs tabs={[{ key: "runs", label: t("Lần chạy") }, { key: "cases", label: t("Bộ case") }, { key: "feedback", label: t("Phản hồi 👍/👎") }]} value={tab} onChange={setTab} />
      {tab === "runs" && <Runs />}
      {tab === "cases" && <Cases onEdit={setDraft} />}
      {tab === "feedback" && <FeedbackList onCase={(f) => { setDraft({ ...blank, name: f.question.slice(0, 80) || t("Từ phản hồi"), agent: f.agent, input: f.question, sourceMessageId: f.messageId }); setTab("cases"); }} />}
      {draft && <CaseSheet draft={draft} onClose={() => setDraft(null)} />}
    </>
  );
}

function Runs() {
  const ws = useWorkspaceId();
  const queries = useQueryClient();
  const runs = useQuery({ queryKey: ["eval-runs", ws], queryFn: () => api.evals.listEvalRuns({ workspaceId: ws, limit: 10 }),
    refetchInterval: (q) => (q.state.data?.runs.some((r) => r.status === "running") ? 5000 : false) });
  const start = useMutation({ mutationFn: () => api.evals.runSuite({ workspaceId: ws }), onSettled: () => queries.invalidateQueries({ queryKey: ["eval-runs"] }) });
  const [open, setOpen] = useState<string | null>(null);
  return (
    <Card fill title={t("Lần chạy")} actions={<button className="btn-primary" disabled={start.isPending} onClick={() => start.mutate()}>{t("Chạy bộ case")}</button>}>
      <ErrorBox error={start.error ? errorMessage(start.error) : runs.error ? errorMessage(runs.error) : null} />
      {runs.isLoading ? <Skeleton /> : runs.data?.runs.length === 0 ? <Empty>{t("Chưa chạy lần nào.")}</Empty> : (
        <div className="space-y-2">
          {runs.data?.runs.map((r) => (
            <div key={r.id} className="rounded-md border border-line">
              <button className="flex w-full items-center gap-3 px-3 py-2 text-left text-sm" onClick={() => setOpen(open === r.id ? null : r.id)}>
                <Badge tone={r.status === "running" ? "sky" : r.passed * 10 >= r.total * 8 ? "emerald" : "rose"}>{r.status === "running" ? t("đang chạy") : t("{p}/{n} đạt", { p: r.passed, n: r.total })}</Badge>
                <span className="flex-1 text-fg-muted"><RelTime at={r.startedAt} /></span>
                {r.status === "failed" && <Badge tone="rose">{t("lỗi")}</Badge>}
              </button>
              {open === r.id && (
                <table className="w-full border-t border-line text-sm">
                  <tbody>{r.results.map((c) => (
                    <tr key={c.caseId} className="border-t border-line align-top">
                      <td className="px-3 py-1.5">{c.passed ? "✅" : "❌"}</td>
                      <td className="py-1.5">{c.name}<div className="text-xs text-danger">{c.failures.join(" · ")}</div></td>
                      <td className="mono text-xs text-fg-muted">{c.toolsCalled.join(", ")}</td>
                      <td className="max-w-md truncate text-xs text-fg-muted" title={c.answer}>{c.answer}</td>
                      <td className="px-3 text-right text-xs text-fg-subtle">{(Number(c.durationMs) / 1000).toFixed(0)}s</td>
                    </tr>
                  ))}</tbody>
                </table>
              )}
            </div>
          ))}
        </div>
      )}
    </Card>
  );
}

function Cases({ onEdit }: { onEdit: (d: Draft) => void }) {
  const ws = useWorkspaceId();
  const queries = useQueryClient();
  const cases = useQuery({ queryKey: ["eval-cases", ws], queryFn: () => api.evals.listCases({ workspaceId: ws }) });
  const seed = useMutation({ mutationFn: () => api.evals.seedDefaultSuite({ workspaceId: ws }), onSettled: () => queries.invalidateQueries({ queryKey: ["eval-cases"] }) });
  const remove = useMutation({ mutationFn: (id: string) => api.evals.deleteCase({ workspaceId: ws, id }), onSettled: () => queries.invalidateQueries({ queryKey: ["eval-cases"] }) });
  const edit = (c: EvalCase) => onEdit({ id: c.id, name: c.name, agent: c.agent, input: c.input, contains: c.criteria?.contains.join("\n") ?? "",
    notContains: c.criteria?.notContains.join("\n") ?? "", tools: c.criteria?.tools.join("\n") ?? "", sourceMessageId: c.sourceMessageId });
  return (
    <Card fill title={t("Bộ case ({n})", { n: cases.data?.cases.length ?? 0 })} actions={<div className="flex gap-2">
      <button className="btn-ghost" disabled={seed.isPending} onClick={() => seed.mutate()}>{t("Nạp bộ mẫu (10)")}</button>
      <button className="btn-primary" onClick={() => onEdit(blank)}>{t("Thêm case")}</button></div>}>
      <ErrorBox error={cases.error ? errorMessage(cases.error) : seed.error ? errorMessage(seed.error) : remove.error ? errorMessage(remove.error) : null} />
      {cases.isLoading ? <Skeleton /> : cases.data?.cases.length === 0 ? <Empty>{t("Chưa có case — nạp bộ mẫu hoặc tạo từ 👎.")}</Empty> : (
        <table className="w-full text-sm"><tbody>{cases.data?.cases.map((c) => (
          <tr key={c.id} className="border-t border-line align-top">
            <td className="py-1.5">{c.name}{c.sourceMessageId && <Badge tone="violet">{t("từ 👎")}</Badge>}<div className="text-xs text-fg-muted">{c.input}</div></td>
            <td className="text-xs text-fg-muted">
              {c.criteria?.contains.length ? <div>{t("có:")} {c.criteria.contains.join(", ")}</div> : null}
              {c.criteria?.notContains.length ? <div>{t("không có:")} {c.criteria.notContains.join(", ")}</div> : null}
              {c.criteria?.tools.length ? <div className="mono">tool: {c.criteria.tools.join(", ")}</div> : null}
            </td>
            <td className="whitespace-nowrap text-right">
              <button className="btn-ghost px-2 py-0.5 text-xs" onClick={() => edit(c)}>{t("Sửa")}</button>
              <button className="btn-ghost px-2 py-0.5 text-xs text-danger" onClick={() => confirm(t("Xoá case \"{name}\"?", { name: c.name })) && remove.mutate(c.id)}>{t("Xoá")}</button>
            </td>
          </tr>
        ))}</tbody></table>
      )}
    </Card>
  );
}

function FeedbackList({ onCase }: { onCase: (f: Feedback) => void }) {
  const ws = useWorkspaceId();
  const [rating, setRating] = useState(-1);
  const list = useQuery({ queryKey: ["feedback", ws, rating], queryFn: () => api.evals.listFeedback({ workspaceId: ws, rating }) });
  return (
    <Card fill title={t("Phản hồi từ Chatbox")} actions={<select className="input w-auto" value={rating} onChange={(e) => setRating(Number(e.target.value))}>
      <option value={-1}>👎</option><option value={1}>👍</option><option value={0}>{t("Tất cả")}</option></select>}>
      <ErrorBox error={list.error ? errorMessage(list.error) : null} />
      {list.isLoading ? <Skeleton /> : list.data?.items.length === 0 ? <Empty>{t("Chưa có phản hồi trong workspace này.")}</Empty> : (
        <div className="space-y-2">{list.data?.items.map((f) => (
          <div key={f.messageId} className="rounded-md border border-line p-2 text-sm">
            <div className="flex items-center gap-2">
              <span>{f.rating > 0 ? "👍" : "👎"}</span><span className="flex-1 font-medium">{f.question || t("(không có câu hỏi)")}</span>
              <span className="text-xs text-fg-subtle"><RelTime at={f.updatedAt} /></span>
              <button className="btn-ghost px-2 py-0.5 text-xs" onClick={() => onCase(f)}>{t("Tạo case")}</button>
            </div>
            {f.reason && <div className="text-xs text-danger">{t("Lý do:")} {f.reason}</div>}
            <div className="mt-1 line-clamp-3 text-xs text-fg-muted">{f.answer}</div>
          </div>
        ))}</div>
      )}
    </Card>
  );
}

function CaseSheet({ draft, onClose }: { draft: Draft; onClose: () => void }) {
  const ws = useWorkspaceId();
  const queries = useQueryClient();
  const [d, setD] = useState(draft);
  const save = useMutation({
    mutationFn: () => api.evals.saveCase({ workspaceId: ws, id: d.id, name: d.name, agent: d.agent, input: d.input, sourceMessageId: d.sourceMessageId,
      criteria: { contains: lines(d.contains), notContains: lines(d.notContains), tools: lines(d.tools) } }),
    onSuccess: () => { void queries.invalidateQueries({ queryKey: ["eval-cases"] }); onClose(); },
  });
  const set = (k: keyof Draft) => (e: { target: { value: string } }) => setD({ ...d, [k]: e.target.value });
  return (
    <Sheet title={d.id ? t("Sửa case") : t("Case mới")} onClose={onClose}>
      <div className="space-y-3">
        <ErrorBox error={save.error ? errorMessage(save.error) : null} />
        <Field label={t("Tên")}><input className="input" value={d.name} onChange={set("name")} /></Field>
        <Field label="Agent"><input className="input mono" value={d.agent} onChange={set("agent")} /></Field>
        <Field label={t("Câu hỏi")}><textarea className="input h-24" value={d.input} onChange={set("input")} /></Field>
        <Field label={t("Câu trả lời phải có (mỗi dòng một cụm)")}><textarea className="input h-20" value={d.contains} onChange={set("contains")} /></Field>
        <Field label={t("Không được có (mỗi dòng một cụm)")}><textarea className="input h-20" value={d.notContains} onChange={set("notContains")} /></Field>
        <Field label={t("Tool phải gọi (mỗi dòng một tên)")}><textarea className="input mono h-16" value={d.tools} onChange={set("tools")} /></Field>
        <button className="btn-primary" disabled={save.isPending || !d.name.trim() || !d.input.trim()} onClick={() => save.mutate()}>{t("Lưu")}</button>
      </div>
    </Sheet>
  );
}
