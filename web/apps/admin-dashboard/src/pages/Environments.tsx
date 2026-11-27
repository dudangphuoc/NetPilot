import { useEffect, useMemo, useState } from "react";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { ArrowRight, Rocket } from "lucide-react";
import { api, errorMessage, type EnvironmentSettings, type EnvironmentState, type GetEnvironmentsResponse } from "@copilot/client";
import { Badge, Card, cx, ErrorBox, Field, locale, PageHeader, Sheet, Skeleton, t, useWorkspaceId } from "@copilot/ui";

const TIERS = ["cheap", "standard", "reasoning"] as const;

/** Editable form of one environment; "" = follow the latest / agent default. */
type Draft = {
  agents: Record<string, string>; templates: Record<string, string>; policy: string; maxSteps: string; toolTimeout: string; budget: string;
  tierModels: Record<string, string>; flags: string;
};

function draftOf(s: EnvironmentSettings | undefined): Draft {
  return {
    agents: Object.fromEntries(Object.entries(s?.agents ?? {}).map(([k, v]) => [k, String(v)])),
    templates: Object.fromEntries(Object.entries(s?.templates ?? {}).map(([k, v]) => [k, String(v)])),
    policy: s?.policyVersion ? String(s.policyVersion) : "", maxSteps: s?.maxSteps ? String(s.maxSteps) : "", toolTimeout: s?.toolTimeoutSeconds ? String(s.toolTimeoutSeconds) : "",
    budget: s?.dailyTokenBudget ? String(s.dailyTokenBudget) : "", tierModels: { ...(s?.tierModels ?? {}) },
    flags: Object.entries(s?.flags ?? {}).map(([k, v]) => `${k}=${v}`).join("\n"),
  };
}

function settingsOf(d: Draft) {
  const ints = (r: Record<string, string>) => Object.fromEntries(Object.entries(r).filter(([, v]) => v).map(([k, v]) => [k, Number(v)]));
  const flags = Object.fromEntries(d.flags.split("\n").map((l) => l.trim()).filter(Boolean).map((l) => { const i = l.indexOf("="); return i < 0 ? [l, "true"] : [l.slice(0, i).trim(), l.slice(i + 1).trim()]; }));
  return {
    agents: ints(d.agents), templates: ints(d.templates), tierModels: Object.fromEntries(Object.entries(d.tierModels).filter(([, v]) => v.trim())), flags,
    policyVersion: d.policy ? Number(d.policy) : undefined, maxSteps: d.maxSteps ? Number(d.maxSteps) : undefined,
    toolTimeoutSeconds: d.toolTimeout ? Number(d.toolTimeout) : undefined, dailyTokenBudget: d.budget ? BigInt(d.budget) : undefined,
  };
}

/** One comparable line of an environment's effective values (compare + promote). */
function linesOf(e: EnvironmentSettings | undefined): Map<string, string> {
  const m = new Map<string, string>();
  for (const [k, v] of Object.entries(e?.agents ?? {})) m.set(`Agent ${k}`, `v${v}`);
  for (const [k, v] of Object.entries(e?.templates ?? {})) m.set(`Template ${k}`, `v${v}`);
  m.set("Policy", e?.policyVersion ? `v${e.policyVersion}` : "—");
  m.set("Max steps", e?.maxSteps ? String(e.maxSteps) : t("theo agent"));
  m.set("Tool timeout", e?.toolTimeoutSeconds ? `${e.toolTimeoutSeconds}s` : t("theo agent"));
  m.set(t("Ngân sách/ngày"), e?.dailyTokenBudget ? Number(e.dailyTokenBudget).toLocaleString(locale()) : t("không giới hạn"));
  for (const tier of TIERS) m.set(`Model ${tier}`, e?.tierModels?.[tier] || t("theo key"));
  const flags = Object.entries(e?.flags ?? {}).map(([k, v]) => `${k}=${v}`).join(", ");
  m.set(t("Cờ"), flags || "—");
  return m;
}

/** S-06: dev and prod of the workspace — pins (agent / template / policy versions), limits, daily token budget, model per
 * tier, flags; differences marked; promote dev → prod after a confirmation listing every change. */
export function Environments() {
  const ws = useWorkspaceId();
  const queries = useQueryClient();
  const data = useQuery({ queryKey: ["environments", ws], queryFn: () => api.agents.getEnvironments({ workspaceId: ws }), enabled: !!ws });
  const [confirm, setConfirm] = useState(false);
  const promote = useMutation({
    mutationFn: () => api.agents.promoteEnvironment({ workspaceId: ws }),
    onSuccess: () => { setConfirm(false); void queries.invalidateQueries({ queryKey: ["environments", ws] }); },
  });
  const dev = data.data?.environments.find((e) => e.name === "dev");
  const prod = data.data?.environments.find((e) => e.name === "prod");
  const changes = useMemo(() => {
    const a = linesOf(prod?.effective), b = linesOf(dev?.effective);
    return [...new Set([...a.keys(), ...b.keys()])].filter((k) => a.get(k) !== b.get(k)).map((k) => ({ key: k, from: a.get(k) ?? "—", to: b.get(k) ?? "—" }));
  }, [dev, prod]);
  return (
    <>
      <PageHeader title={t("Môi trường")} actions={
        <button className="btn-primary" disabled={!data.data || changes.length === 0} onClick={() => setConfirm(true)} title={changes.length === 0 ? t("prod đã giống dev") : undefined}>
          <Rocket size={14} /> {t("Thăng cấp dev → prod")}{changes.length > 0 && ` (${changes.length})`}
        </button>}>
        {t("Chatbox và API chạy prod; Playground và Evals chạy dev. Ô để trống = theo bản mới nhất (agent đã publish, template, policy) hoặc giới hạn của agent.")}
      </PageHeader>
      <ErrorBox error={data.error ? errorMessage(data.error) : null} />
      {!data.data ? <Skeleton rows={6} /> : (
        <div className="grid gap-4 xl:grid-cols-2">
          {[dev, prod].map((e) => e && <EnvCard key={e.name} env={e} other={e.name === "dev" ? prod : dev} data={data.data!} />)}
        </div>
      )}
      {confirm && (
        <Sheet title={t("Thăng cấp dev → prod")} onClose={() => setConfirm(false)}>
          <p className="mb-3 text-sm text-fg-muted">{t("prod sẽ ghim đúng những gì dev đang chạy. Các lượt chat mới dùng ngay cấu hình này.")}</p>
          <table className="w-full text-sm">
            <thead><tr className="text-left text-xs text-fg-muted"><th className="py-1">{t("Mục")}</th><th>prod</th><th /><th>{t("sau khi thăng cấp")}</th></tr></thead>
            <tbody>{changes.map((c) => (
              <tr key={c.key} className="border-t border-line"><td className="py-1.5 pr-2">{c.key}</td><td className="text-fg-muted">{c.from}</td><td><ArrowRight size={12} /></td><td className="font-medium">{c.to}</td></tr>
            ))}</tbody>
          </table>
          <ErrorBox error={promote.error ? errorMessage(promote.error) : null} />
          <div className="mt-4 flex gap-2">
            <button className="btn-primary" disabled={promote.isPending} onClick={() => promote.mutate()}><Rocket size={14} /> {t("Xác nhận thăng cấp")}</button>
            <button className="btn-ghost" onClick={() => setConfirm(false)}>{t("Huỷ")}</button>
          </div>
        </Sheet>
      )}
    </>
  );
}

function EnvCard({ env, other, data }: { env: EnvironmentState; other?: EnvironmentState; data: GetEnvironmentsResponse }) {
  const ws = useWorkspaceId();
  const queries = useQueryClient();
  const [draft, setDraft] = useState<Draft>(() => draftOf(env.settings));
  useEffect(() => setDraft(draftOf(env.settings)), [env.settings]);
  const models = useQuery({ queryKey: ["my-models", ws], queryFn: () => api.providers.listMyModels({ workspaceId: ws }) });
  const save = useMutation({
    mutationFn: () => api.agents.saveEnvironment({ workspaceId: ws, name: env.name, settings: settingsOf(draft) }),
    onSuccess: () => queries.invalidateQueries({ queryKey: ["environments", ws] }),
  });
  const mine = linesOf(env.effective), theirs = linesOf(other?.effective);
  const differs = (key: string) => mine.get(key) !== theirs.get(key);
  const set = (patch: Partial<Draft>) => setDraft((d) => ({ ...d, ...patch }));
  const when = (ts?: { seconds: bigint }) => (ts ? new Date(Number(ts.seconds) * 1000).toLocaleString(locale()) : "");
  return (
    <Card title={<span className="flex items-center gap-2">{env.name}<Badge tone={env.name === "prod" ? "emerald" : "sky"}>{env.name === "prod" ? "Chatbox · API" : "Playground · Evals"}</Badge></span>}
      actions={<span className="text-xs text-fg-muted">{env.updatedAt ? t("Cập nhật {w}", { w: when(env.updatedAt) }) : t("Chưa cấu hình")}{env.promotedAt && ` · ${t("thăng cấp {w}", { w: when(env.promotedAt) })}`}</span>}>
      <Section title="Agents">
        {data.agents.length === 0 && <p className="text-xs text-fg-muted">{t("Workspace chưa publish agent nào.")}</p>}
        {data.agents.map((a) => (
          <Row key={a.key} label={a.key} hint={a.name} differs={differs(`Agent ${a.key}`)}>
            <select className="input" value={draft.agents[a.key] ?? ""} onChange={(e) => set({ agents: { ...draft.agents, [a.key]: e.target.value } })}>
              <option value="">{t("Mới nhất (v{n})", { n: a.publishedVersion })}</option>
              {Array.from({ length: a.publishedVersion }, (_, i) => a.publishedVersion - i).map((v) => <option key={v} value={v}>v{v}</option>)}
            </select>
          </Row>
        ))}
      </Section>
      {data.templates.length > 0 && <Section title="Templates">
        {data.templates.map((tp) => (
          <Row key={tp.key} label={tp.key} differs={differs(`Template ${tp.key}`)}>
            <select className="input" value={draft.templates[tp.key] ?? ""} onChange={(e) => set({ templates: { ...draft.templates, [tp.key]: e.target.value } })}>
              <option value="">{t("Mới nhất (v{n})", { n: Math.max(...tp.versions) })}</option>
              {[...tp.versions].reverse().map((v) => <option key={v} value={v}>v{v}</option>)}
            </select>
          </Row>
        ))}
      </Section>}
      <Section title={t("Policy & giới hạn")}>
        <Row label="Policy" differs={differs("Policy")}>
          <select className="input" value={draft.policy} onChange={(e) => set({ policy: e.target.value })}>
            <option value="">{data.latestPolicyVersion ? t("Mới nhất (v{n})", { n: data.latestPolicyVersion }) : t("Chưa có policy")}</option>
            {Array.from({ length: data.latestPolicyVersion ?? 0 }, (_, i) => (data.latestPolicyVersion ?? 0) - i).map((v) => <option key={v} value={v}>v{v}</option>)}
          </select>
        </Row>
        <Row label="Max steps" differs={differs("Max steps")}><input className="input" type="number" min={1} max={64} placeholder={t("theo agent")} value={draft.maxSteps} onChange={(e) => set({ maxSteps: e.target.value })} /></Row>
        <Row label="Tool timeout (s)" differs={differs("Tool timeout")}><input className="input" type="number" min={1} max={600} placeholder={t("theo agent")} value={draft.toolTimeout} onChange={(e) => set({ toolTimeout: e.target.value })} /></Row>
        <Row label={t("Ngân sách token/ngày")} differs={differs(t("Ngân sách/ngày"))}><input className="input" type="number" min={1000} step={1000} placeholder={t("không giới hạn")} value={draft.budget} onChange={(e) => set({ budget: e.target.value })} /></Row>
      </Section>
      <Section title={t("Model theo tier")}>
        <datalist id={`models-${env.name}`}>{models.data?.models.map((m) => <option key={m.model} value={m.model} />)}</datalist>
        {TIERS.map((tier) => (
          <Row key={tier} label={tier} differs={differs(`Model ${tier}`)}>
            <input className="input mono" list={`models-${env.name}`} placeholder={t("theo key")} value={draft.tierModels[tier] ?? ""} onChange={(e) => set({ tierModels: { ...draft.tierModels, [tier]: e.target.value } })} />
          </Row>
        ))}
      </Section>
      <Section title={t("Cờ tính năng")}>
        <Field label={t("Mỗi dòng key=value; prompt đọc bằng {{env.flags.key}}")}>
          <textarea className={cx("input mono h-20 text-xs", differs(t("Cờ")) && "border-amber-400")} value={draft.flags} onChange={(e) => set({ flags: e.target.value })} spellCheck={false} />
        </Field>
      </Section>
      <ErrorBox error={save.error ? errorMessage(save.error) : null} />
      <div className="mt-3 flex items-center gap-3">
        <button className="btn-primary" disabled={save.isPending} onClick={() => save.mutate()}>{t("Lưu {env}", { env: env.name })}</button>
        {save.isSuccess && <span className="text-xs text-success">{t("Đã lưu")}</span>}
        <span className="ml-auto flex items-center gap-1 text-xs text-fg-muted"><span className="inline-block h-2 w-2 rounded-full bg-amber-400" />{t("khác môi trường kia")}</span>
      </div>
    </Card>
  );
}

function Section({ title, children }: { title: string; children: React.ReactNode }) {
  return <div className="mb-4"><div className="mb-1.5 text-xs font-semibold uppercase tracking-wide text-fg-subtle">{title}</div><div className="space-y-1.5">{children}</div></div>;
}

function Row({ label, hint, differs, children }: { label: string; hint?: string; differs?: boolean; children: React.ReactNode }) {
  return (
    <div className="grid grid-cols-[minmax(0,180px)_1fr] items-center gap-2">
      <div className="min-w-0 text-sm">
        <span className="flex items-center gap-1.5">{differs && <span className="inline-block h-2 w-2 shrink-0 rounded-full bg-amber-400" aria-label={t("khác môi trường kia")} />}<span className="truncate mono">{label}</span></span>
        {hint && <span className="block truncate text-xs text-fg-muted">{hint}</span>}
      </div>
      {children}
    </div>
  );
}
