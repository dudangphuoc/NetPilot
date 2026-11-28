import { useState } from "react";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { api, errorMessage, type EvalCase, type EvalRun, type Feedback } from "@copilot/client";
import { Badge, Card, Empty, ErrorBox, Field, PageHeader, RelTime, Sheet, Skeleton, Tabs, t } from "@copilot/ui";
import { useWorkspaceId } from "@copilot/ui";

type Draft = { id: string; name: string; agent: string; input: string; contains: string; notContains: string; tools: string; sourceMessageId: string;
  suite: string; history: string; noTools: boolean; args: string };
const blank: Draft = { id: "", name: "", agent: "auto", input: "", contains: "", notContains: "", tools: "", sourceMessageId: "", suite: "default", history: "", noTools: false, args: "" };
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

type Run = EvalRun;

/** C-50 metrics of a run: pass rate, how the tool decision went (ok / missed / wrong / extra over cases with a tool
 * rule), tool errors, steps and time. */
function metrics(r: Run) {
  const n = r.results.length || 1;
  const judged = r.results.filter((c) => c.decision && c.decision !== "none");
  const count = (d: string) => judged.filter((c) => c.decision === d).length;
  return {
    pass: r.results.filter((c) => c.passed).length / n, decision: judged.length ? count("ok") / judged.length : NaN, judged: judged.length,
    missed: count("missed"), wrong: count("wrong"), extra: count("extra"), toolErrors: r.results.reduce((a, c) => a + c.toolErrors, 0),
    steps: r.results.reduce((a, c) => a + c.steps, 0) / n, seconds: r.results.reduce((a, c) => a + Number(c.durationMs), 0) / n / 1000,
  };
}
const pct = (x: number) => (Number.isNaN(x) ? "—" : `${Math.round(x * 100)}%`);
const label = (r: Run) => `${r.model || t("mặc định")}${r.suite ? ` · ${r.suite}` : ""}${r.repeats > 1 ? ` ×${r.repeats}` : ""}`;

function Runs() {
  const ws = useWorkspaceId();
  const queries = useQueryClient();
  const runs = useQuery({ queryKey: ["eval-runs", ws], queryFn: () => api.evals.listEvalRuns({ workspaceId: ws, limit: 20 }),
    refetchInterval: (q) => (q.state.data?.runs.some((r) => r.status === "running") ? 5000 : false) });
  const models = useQuery({ queryKey: ["my-models", ws], queryFn: () => api.providers.listMyModels({ workspaceId: ws }) });
  const [form, setForm] = useState({ suite: "tools", model: "", repeats: 3 });
  const start = useMutation({ mutationFn: () => api.evals.runSuite({ workspaceId: ws, ...form }), onSettled: () => queries.invalidateQueries({ queryKey: ["eval-runs"] }) });
  const [open, setOpen] = useState<string | null>(null);
  const [picked, setPicked] = useState<string[]>([]);
  const list = runs.data?.runs ?? [];
  const compare = list.filter((r) => picked.includes(r.id));
  const choices = [...new Set((models.data?.models ?? []).map((m) => m.model))];
  return (
    <>
      <Card title={t("Chạy bộ case")} className="mb-4">
        <div className="flex flex-wrap items-end gap-3">
          <Field label={t("Bộ")}><select className="input w-40" value={form.suite} onChange={(e) => setForm({ ...form, suite: e.target.value })}>
            <option value="tools">{t("Đo gọi tool")}</option><option value="default">{t("Bộ mẫu")}</option><option value="">{t("Tất cả")}</option></select></Field>
          <Field label="Model"><select className="input mono w-56" value={form.model} onChange={(e) => setForm({ ...form, model: e.target.value })}>
            <option value="">{t("Mặc định của workspace")}</option>{choices.map((m) => <option key={m} value={m}>{m}</option>)}</select></Field>
          <Field label={t("Lặp mỗi case")}><select className="input w-24" value={form.repeats} onChange={(e) => setForm({ ...form, repeats: Number(e.target.value) })}>
            {[1, 2, 3, 5].map((n) => <option key={n} value={n}>×{n}</option>)}</select></Field>
          <button className="btn-primary" disabled={start.isPending} onClick={() => start.mutate()}>{t("Chạy")}</button>
        </div>
        <p className="mt-2 text-xs text-fg-muted">{t("Model nhỏ không ổn định giữa các lần — lặp ×3 để số liệu đáng tin. Chạy ở môi trường Dev, không ghi vào hội thoại nào.")}</p>
        <ErrorBox error={start.error ? errorMessage(start.error) : runs.error ? errorMessage(runs.error) : null} />
      </Card>
      {compare.length >= 2 && <Compare runs={compare} />}
      <Card title={t("Lần chạy")} actions={picked.length > 0 && <button className="btn-ghost" onClick={() => setPicked([])}>{t("Bỏ chọn")}</button>}>
        {runs.isLoading ? <Skeleton /> : list.length === 0 ? <Empty>{t("Chưa chạy lần nào.")}</Empty> : (
          <div className="space-y-2">
            <p className="text-xs text-fg-muted">{t("Chọn từ 2 lần chạy để so sánh từng case giữa các model.")}</p>
            {list.map((r) => {
              const m = metrics(r);
              return (
                <div key={r.id} className="rounded-md border border-line">
                  <div className="flex items-center gap-3 px-3 py-2 text-sm">
                    <input type="checkbox" checked={picked.includes(r.id)} disabled={r.status === "running"}
                      onChange={(e) => setPicked(e.target.checked ? [...picked, r.id] : picked.filter((x) => x !== r.id))} aria-label={t("So sánh")} />
                    <button className="flex flex-1 flex-wrap items-center gap-3 text-left" onClick={() => setOpen(open === r.id ? null : r.id)}>
                      <Badge tone={r.status === "running" ? "sky" : r.passed * 10 >= r.total * 8 ? "emerald" : "rose"}>
                        {r.status === "running" ? t("đang chạy {done}/{n}", { done: r.results.length, n: r.total }) : t("{p}/{n} đạt", { p: r.passed, n: r.total })}</Badge>
                      <span className="mono text-xs">{label(r)}</span>
                      {m.judged > 0 && <span className="text-xs text-fg-muted">{t("quyết định đúng {p}", { p: pct(m.decision) })} · {t("bỏ sót {n}", { n: m.missed })} · {t("sai tool {n}", { n: m.wrong })} · {t("gọi thừa {n}", { n: m.extra })}</span>}
                      <span className="ml-auto text-xs text-fg-subtle"><RelTime at={r.startedAt} /></span>
                      {r.status === "failed" && <Badge tone="rose">{t("lỗi")}</Badge>}
                    </button>
                  </div>
                  {open === r.id && <RunDetail r={r} />}
                </div>
              );
            })}
          </div>
        )}
      </Card>
    </>
  );
}

function RunDetail({ r }: { r: Run }) {
  const m = metrics(r);
  return (
    <div className="border-t border-line">
      <div className="grid grid-cols-2 gap-2 p-3 text-xs sm:grid-cols-4 lg:grid-cols-7">
        {[[t("Đạt"), pct(m.pass)], [t("Quyết định đúng"), pct(m.decision)], [t("Bỏ sót tool"), m.missed], [t("Sai tool"), m.wrong], [t("Gọi thừa"), m.extra],
          [t("Lỗi tool"), m.toolErrors], [t("Bước / giây TB"), `${m.steps.toFixed(1)} / ${m.seconds.toFixed(1)}s`]].map(([k, v]) => (
          <div key={String(k)} className="rounded-md border border-line p-2"><div className="text-fg-subtle">{k}</div><div className="mt-0.5 text-sm font-medium tabular-nums">{v}</div></div>
        ))}
      </div>
      <table className="w-full text-sm">
        <tbody>{r.results.map((c, i) => (
          <tr key={`${c.caseId}-${c.repeat}-${i}`} className="border-t border-line align-top">
            <td className="px-3 py-1.5">{c.passed ? "✅" : "❌"}</td>
            <td className="py-1.5">{c.name}{c.repeat > 1 && <span className="text-xs text-fg-subtle"> #{c.repeat}</span>}
              {c.decision !== "none" && c.decision !== "ok" && <Badge tone="amber">{c.decision}</Badge>}
              <div className="text-xs text-danger">{c.failures.join(" · ")}</div></td>
            <td className="mono max-w-xs text-xs text-fg-muted">{c.arguments.length ? c.arguments.map((a, j) => <div key={j} className="truncate" title={a}>{a}</div>) : c.toolsCalled.join(", ")}</td>
            <td className="max-w-md truncate text-xs text-fg-muted" title={c.answer}>{c.answer}</td>
            <td className="px-3 text-right text-xs text-fg-subtle">{c.steps} · {(Number(c.durationMs) / 1000).toFixed(0)}s</td>
          </tr>
        ))}</tbody>
      </table>
    </div>
  );
}

/** Case × run matrix: passes over repeats per case, so models can be compared case by case. */
function Compare({ runs }: { runs: Run[] }) {
  const names = [...new Set(runs.flatMap((r) => r.results.map((c) => c.name)))].sort();
  const cell = (r: Run, name: string) => {
    const xs = r.results.filter((c) => c.name === name);
    return xs.length ? { ok: xs.filter((c) => c.passed).length, n: xs.length, decision: xs.find((c) => c.decision !== "ok" && c.decision !== "none")?.decision } : null;
  };
  return (
    <Card title={t("So sánh")} className="mb-4">
      <div className="overflow-x-auto">
        <table className="w-full text-xs">
          <thead><tr className="text-left text-fg-muted">
            <th className="px-3 py-2 font-medium">Case</th>
            {runs.map((r) => <th key={r.id} className="px-3 py-2 font-medium"><span className="mono">{label(r)}</span></th>)}
          </tr></thead>
          <tbody>
            <tr className="border-t border-line font-medium">
              <td className="px-3 py-1.5">{t("Quyết định đúng / đạt")}</td>
              {runs.map((r) => { const m = metrics(r); return <td key={r.id} className="px-3 py-1.5 tabular-nums">{pct(m.decision)} / {pct(m.pass)}</td>; })}
            </tr>
            {names.map((name) => (
              <tr key={name} className="border-t border-line">
                <td className="px-3 py-1.5">{name}</td>
                {runs.map((r) => {
                  const c = cell(r, name);
                  return <td key={r.id} className={`px-3 py-1.5 tabular-nums ${!c ? "text-fg-subtle" : c.ok === c.n ? "text-success" : c.ok === 0 ? "text-danger" : "text-warning"}`}>
                    {c ? `${c.ok}/${c.n}` : "—"}{c?.decision && <span className="ml-1 text-fg-subtle">{c.decision}</span>}</td>;
                })}
              </tr>
            ))}
          </tbody>
        </table>
      </div>
    </Card>
  );
}

function Cases({ onEdit }: { onEdit: (d: Draft) => void }) {
  const ws = useWorkspaceId();
  const queries = useQueryClient();
  const cases = useQuery({ queryKey: ["eval-cases", ws], queryFn: () => api.evals.listCases({ workspaceId: ws }) });
  const seed = useMutation({ mutationFn: (suite: string) => api.evals.seedDefaultSuite({ workspaceId: ws, suite }), onSettled: () => queries.invalidateQueries({ queryKey: ["eval-cases"] }) });
  const remove = useMutation({ mutationFn: (id: string) => api.evals.deleteCase({ workspaceId: ws, id }), onSettled: () => queries.invalidateQueries({ queryKey: ["eval-cases"] }) });
  const edit = (c: EvalCase) => onEdit({ id: c.id, name: c.name, agent: c.agent, input: c.input, contains: c.criteria?.contains.join("\n") ?? "",
    notContains: c.criteria?.notContains.join("\n") ?? "", tools: c.criteria?.tools.join("\n") ?? "", sourceMessageId: c.sourceMessageId,
    suite: c.suite || "default", history: c.history.join("\n---\n"), noTools: c.criteria?.noTools ?? false, args: c.criteria?.args.join("\n") ?? "" });
  return (
    <Card title={t("Bộ case ({n})", { n: cases.data?.cases.length ?? 0 })} actions={<div className="flex gap-2">
      <button className="btn-ghost" disabled={seed.isPending} onClick={() => seed.mutate("default")}>{t("Nạp bộ mẫu (10)")}</button>
      <button className="btn-ghost" disabled={seed.isPending} onClick={() => seed.mutate("tools")}>{t("Nạp bộ đo tool (30)")}</button>
      <button className="btn-primary" onClick={() => onEdit(blank)}>{t("Thêm case")}</button></div>}>
      <ErrorBox error={cases.error ? errorMessage(cases.error) : seed.error ? errorMessage(seed.error) : remove.error ? errorMessage(remove.error) : null} />
      {cases.isLoading ? <Skeleton /> : cases.data?.cases.length === 0 ? <Empty>{t("Chưa có case — nạp bộ mẫu hoặc tạo từ 👎.")}</Empty> : (
        <table className="w-full text-sm"><tbody>{cases.data?.cases.map((c) => (
          <tr key={c.id} className="border-t border-line align-top">
            <td className="py-1.5">{c.name} <Badge tone="slate">{c.suite}</Badge>{c.sourceMessageId && <Badge tone="violet">{t("từ 👎")}</Badge>}
              <div className="text-xs text-fg-muted">{c.input}</div>
              {c.history.length > 0 && <div className="text-xs text-fg-subtle">{t("sau {n} lượt hội thoại", { n: c.history.length })}</div>}</td>
            <td className="text-xs text-fg-muted">
              {c.criteria?.contains.length ? <div>{t("có:")} {c.criteria.contains.join(", ")}</div> : null}
              {c.criteria?.notContains.length ? <div>{t("không có:")} {c.criteria.notContains.join(", ")}</div> : null}
              {c.criteria?.tools.length ? <div className="mono">tool: {c.criteria.tools.join(", ")}</div> : null}
              {c.criteria?.noTools ? <div>{t("không được gọi tool")}</div> : null}
              {c.criteria?.args.length ? <div className="mono">{c.criteria.args.join("; ")}</div> : null}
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
    <Card title={t("Phản hồi từ Chatbox")} actions={<select className="input w-auto" value={rating} onChange={(e) => setRating(Number(e.target.value))}>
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
      suite: d.suite, history: d.history.split(/\n-{3,}\n/).map((x) => x.trim()).filter(Boolean),
      criteria: { contains: lines(d.contains), notContains: lines(d.notContains), tools: lines(d.tools), noTools: d.noTools, args: lines(d.args) } }),
    onSuccess: () => { void queries.invalidateQueries({ queryKey: ["eval-cases"] }); onClose(); },
  });
  const set = (k: Exclude<keyof Draft, "noTools">) => (e: { target: { value: string } }) => setD({ ...d, [k]: e.target.value });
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
        <label className="flex items-center gap-2 text-sm"><input type="checkbox" checked={d.noTools} onChange={(e) => setD({ ...d, noTools: e.target.checked })} /> {t("Không được gọi tool nào")}</label>
        <Field label={t("Tham số phải có (mỗi dòng: tool: a|b)")}><textarea className="input mono h-16" placeholder="get_weather: Tokyo" value={d.args} onChange={set("args")} /></Field>
        <Field label={t("Bộ")}><input className="input mono" value={d.suite} onChange={set("suite")} /></Field>
        <Field label={t("Hội thoại trước đó (các lượt cách nhau bằng dòng ---; bắt đầu từ người dùng)")}><textarea className="input h-24" value={d.history} onChange={set("history")} /></Field>
        <button className="btn-primary" disabled={save.isPending || !d.name.trim() || !d.input.trim()} onClick={() => save.mutate()}>{t("Lưu")}</button>
      </div>
    </Sheet>
  );
}
