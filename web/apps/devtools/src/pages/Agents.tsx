import { useState } from "react";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { api, errorMessage } from "@copilot/client";
import { Badge, Card, Empty, ErrorBox, Field, PageHeader, RelTime, Sheet, Skeleton, Tabs, t } from "@copilot/ui";
import { useWorkspaceId } from "@copilot/ui";

/** S-08: agents (draft → publish) and prompt templates. */
export function Agents() {
  const ws = useWorkspaceId();
  const [tab, setTab] = useState<"agents" | "templates">("agents");
  const [editing, setEditing] = useState<string | null>(null);
  const agents = useQuery({ queryKey: ["agents", ws], queryFn: () => api.agents.listAgents({ workspaceId: ws }) });
  return (
    <>
      <PageHeader title="Agents" actions={tab === "agents" && <button className="btn-primary" onClick={() => setEditing("")}>{t("Agent mới")}</button>}>
        {t("Bản nháp là version kế tiếp; version đã publish không đổi. Agent MAF đăng ký trong mã, không sửa ở đây.")}
      </PageHeader>
      <Tabs tabs={[{ key: "agents", label: "Agents" }, { key: "templates", label: "Templates (partial)" }]} value={tab} onChange={setTab} />
      {tab === "templates" ? <Templates defaults={Object.fromEntries((agents.data?.runtime ?? []).flatMap((r) => Object.entries(r.defaultTemplates)))} /> : (<>
        <Card title={t("Agent trong mã (built-in, MAF)")} className="mb-4">
          <table className="w-full text-sm">
            <tbody>{(agents.data?.runtime ?? []).map((r) => (
              <tr key={r.key} className="border-t border-line align-top">
                <td className="py-1.5 mono">{r.key}</td><td>{r.name}</td>
                <td><Badge tone={r.kind === "builtin" ? "slate" : r.kind === "maf_runner" ? "violet" : "sky"}>{r.kind === "maf_runner" ? "MAF runner" : r.kind === "maf" ? "MAF" : "built-in"}</Badge>{r.dynamic && <Badge tone="emerald">{t("chuyên gia động")}</Badge>}</td>
                <td className="mono text-xs text-fg-muted">{r.tools.join(", ") || (r.dynamic ? t("nạp theo nhu cầu") : "—")}</td>
                <td className="text-xs text-fg-muted">{Object.keys(r.defaultTemplates).map((k) => `{{> ${k}}}`).join(" ")}</td>
              </tr>
            ))}</tbody>
          </table>
        </Card>
        <Card fill title={t("Agent của workspace")}>
          <ErrorBox error={agents.error ? errorMessage(agents.error) : null} />
          {agents.isLoading ? <Skeleton /> : (agents.data?.agents.length ?? 0) === 0 ? <Empty>{t("Chưa có agent trong workspace (agent built-in như hello, maf-hello vẫn chạy được).")}</Empty> : (
            <table className="w-full text-sm">
              <thead className="text-left text-xs text-fg-muted"><tr><th className="pb-2">Key</th><th>{t("Tên")}</th><th>Published</th><th>{t("Nháp")}</th><th className="text-right">{t("Cập nhật")}</th></tr></thead>
              <tbody>{agents.data!.agents.map((a) => (
                <tr key={a.key} className="cursor-pointer border-t border-line hover:bg-surface-2" onClick={() => setEditing(a.key)}>
                  <td className="py-1.5 mono">{a.key}</td><td>{a.name}</td>
                  <td>{a.publishedVersion ? <Badge tone="emerald">v{a.publishedVersion}</Badge> : "—"}</td>
                  <td>{a.draftVersion ? <Badge tone="amber">v{a.draftVersion}</Badge> : "—"}</td>
                  <td className="text-right text-fg-muted"><RelTime at={a.updatedAt} /></td>
                </tr>
              ))}</tbody>
            </table>
          )}
        </Card>
      </>)}
      {editing !== null && <AgentEditor agentKey={editing} onClose={() => setEditing(null)} />}
    </>
  );
}

function AgentEditor({ agentKey, onClose }: { agentKey: string; onClose: () => void }) {
  const ws = useWorkspaceId();
  const queries = useQueryClient();
  const existing = useQuery({
    queryKey: ["agent", ws, agentKey], enabled: !!agentKey, retry: false,
    queryFn: async () => { try { return await api.agents.getAgent({ workspaceId: ws, ref: `${agentKey}@draft` }); } catch { return await api.agents.getAgent({ workspaceId: ws, ref: agentKey }); } },
  });
  const [form, setForm] = useState<{ key: string; name: string; description: string; instructions: string; variables: string; tools: string; tier: string; maxSteps: number; allowClientTools: boolean } | null>(null);
  const loaded = existing.data;
  const f = form ?? (loaded ? {
    key: loaded.key, name: loaded.name, description: loaded.description, instructions: loaded.spec?.instructions ?? "", variables: loaded.spec?.variablesJson ?? "",
    tools: (loaded.spec?.tools ?? []).join(", "), tier: loaded.spec?.tier || "standard", maxSteps: loaded.spec?.maxSteps ?? 16, allowClientTools: loaded.spec?.allowClientTools ?? false,
  } : { key: agentKey, name: "", description: "", instructions: t("Bạn là {{agent}}."), variables: "", tools: "get_*", tier: "standard", maxSteps: 16, allowClientTools: false });
  const set = (patch: Partial<typeof f>) => setForm({ ...f, ...patch });
  const save = useMutation({
    mutationFn: () => api.agents.saveDraft({ workspaceId: ws, key: f.key, name: f.name, description: f.description, spec: {
      instructions: f.instructions, variablesJson: f.variables, tools: f.tools.split(",").map((t) => t.trim()).filter(Boolean), tier: f.tier, maxSteps: f.maxSteps, allowClientTools: f.allowClientTools, toolTimeoutSeconds: 60,
    } }),
    onSuccess: () => queries.invalidateQueries({ queryKey: ["agents"] }),
  });
  const publish = useMutation({ mutationFn: () => api.agents.publish({ workspaceId: ws, key: f.key }), onSuccess: () => { queries.invalidateQueries({ queryKey: ["agents"] }); onClose(); } });
  const err = save.error ?? publish.error;
  return (
    <Sheet title={agentKey ? `Agent ${agentKey}` : t("Agent mới")} onClose={onClose} wide>
      <div className="space-y-3">
        {loaded && <div className="text-xs text-fg-muted">{t("Đang xem v{v} ({state})", { v: loaded.version, state: loaded.state })}</div>}
        <ErrorBox error={err ? errorMessage(err) : null} />
        <div className="grid grid-cols-2 gap-3">
          <Field label="Key (slug)"><input className="input mono" value={f.key} disabled={!!agentKey} onChange={(e) => set({ key: e.target.value })} /></Field>
          <Field label={t("Tên")}><input className="input" value={f.name} onChange={(e) => set({ name: e.target.value })} /></Field>
        </div>
        <Field label={t("Mô tả")}><input className="input" value={f.description} onChange={(e) => set({ description: e.target.value })} /></Field>
        <Field label={t("Instructions (Handlebars: {{biến}}, {{> template}})")}><textarea className="input mono h-48 text-xs" value={f.instructions} onChange={(e) => set({ instructions: e.target.value })} /></Field>
        <Field label={t("Biến (JSON object)")}><input className="input mono" value={f.variables} onChange={(e) => set({ variables: e.target.value })} placeholder='{"team":"CSKH"}' /></Field>
        <div className="grid grid-cols-3 gap-3">
          <Field label={t("Tools (phẩy, glob _*)")}><input className="input mono" value={f.tools} onChange={(e) => set({ tools: e.target.value })} /></Field>
          <Field label="Tier"><select className="input" value={f.tier} onChange={(e) => set({ tier: e.target.value })}>{["cheap", "standard", "reasoning"].map((t) => <option key={t}>{t}</option>)}</select></Field>
          <Field label="Max steps"><input className="input" type="number" value={f.maxSteps} onChange={(e) => set({ maxSteps: Number(e.target.value) })} /></Field>
        </div>
        <label className="flex items-center gap-2 text-sm"><input type="checkbox" checked={f.allowClientTools} onChange={(e) => set({ allowClientTools: e.target.checked })} /> {t("Cho phép tool phía client")}</label>
        <div className="flex gap-2">
          <button className="btn-ghost" disabled={save.isPending} onClick={() => save.mutate()}>{save.isSuccess ? t("Đã lưu nháp v{v}", { v: save.data.version }) : t("Lưu nháp")}</button>
          <button className="btn-primary" disabled={publish.isPending} onClick={() => save.mutateAsync().then(() => publish.mutate())}>{t("Lưu & publish")}</button>
        </div>
      </div>
    </Sheet>
  );
}

function Templates({ defaults }: { defaults: Record<string, string> }) {
  const ws = useWorkspaceId();
  const queries = useQueryClient();
  const q = useQuery({ queryKey: ["templates", ws], queryFn: () => api.agents.listTemplates({ workspaceId: ws }) });
  const [key, setKey] = useState("");
  const [body, setBody] = useState("");
  const save = useMutation({ mutationFn: () => api.agents.saveTemplate({ workspaceId: ws, key, body }), onSuccess: () => queries.invalidateQueries({ queryKey: ["templates"] }) });
  return (
    <div className="grid gap-4 lg:min-h-0 lg:flex-1 lg:grid-rows-[minmax(0,1fr)] lg:grid-cols-2">
      <Card fill title="Templates">
        {Object.entries(defaults).filter(([k]) => !q.data?.templates.some((x) => x.key === k)).map(([k, v]) => (
          <button key={k} className="block w-full rounded px-2 py-1.5 text-left text-sm hover:bg-surface-2" onClick={() => { setKey(k); setBody(v); }}>
            <span className="mono">{`{{> ${k}}}`}</span> <Badge tone="slate">{t("mặc định trong mã")}</Badge>
          </button>
        ))}
        {(q.data?.templates.length ?? 0) === 0 && Object.keys(defaults).length === 0 ? <Empty>{t("Chưa có template.")}</Empty> : q.data?.templates.map((x) => (
          <button key={x.key} className="block w-full rounded px-2 py-1.5 text-left text-sm hover:bg-surface-2" onClick={() => { setKey(x.key); setBody(x.body); }}>
            <span className="mono">{`{{> ${x.key}}}`}</span> <Badge>v{x.version}</Badge>{x.key in defaults && <Badge tone="amber">{t("ghi đè mặc định")}</Badge>}
          </button>
        ))}
        <p className="mt-2 text-xs text-fg-muted">{t("Run đang chạy giữ bản đã render lúc bắt đầu (snapshot); bản mới áp dụng cho lượt sau.")}</p>
      </Card>
      <Card fill title={t("Sửa / tạo (mỗi lần lưu là version mới)")}>
        <ErrorBox error={save.error ? errorMessage(save.error) : null} />
        <Field label="Key"><input className="input mono mb-2" value={key} onChange={(e) => setKey(e.target.value)} /></Field>
        <Field label={t("Nội dung")}><textarea className="input mono h-40 text-xs" value={body} onChange={(e) => setBody(e.target.value)} /></Field>
        <button className="btn-primary mt-2" disabled={!key || !body} onClick={() => save.mutate()}>{t("Lưu version mới")}</button>
      </Card>
    </div>
  );
}
