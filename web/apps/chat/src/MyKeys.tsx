import { useState } from "react";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { api, errorMessage, ConnectionOwner, ProviderProtocol, ProviderType, type TestConnectionResponse } from "@copilot/client";
import { Badge, ErrorBox, Field, Sheet, useSession, useWorkspaceId, t } from "@copilot/ui";
import { Connectors } from "./Connectors";
import { McpClients } from "./McpClients";

const presets = [
  { type: ProviderType.OPENAI_COMPATIBLE, label: "OpenAI", endpoint: "https://api.openai.com/v1", model: "gpt-4.1-mini" },
  { type: ProviderType.OPENAI_COMPATIBLE, label: "OpenAI-compatible (OpenRouter, Groq, vLLM…)", endpoint: "https://openrouter.ai/api/v1", model: "" },
  { type: ProviderType.DEEPSEEK, label: "DeepSeek", endpoint: "https://api.deepseek.com", model: "deepseek-flash" },
  { type: ProviderType.ANTHROPIC, label: "Anthropic", endpoint: "https://api.anthropic.com", model: "claude-sonnet-4-5" },
  { type: ProviderType.OPENAI_COMPATIBLE, label: "Google Gemini (AI Studio)", endpoint: "https://generativelanguage.googleapis.com/v1beta/openai", model: "gemini-2.5-flash" },
  { type: ProviderType.TYPESAFE, label: "TypeSafe (decision)", endpoint: "https://api.typesafe.ai", model: "jev-latest" },
];
const ownerLabel: Record<number, string> = { [ConnectionOwner.INSTANCE]: "hệ thống", [ConnectionOwner.WORKSPACE]: "workspace", [ConnectionOwner.USER]: "của tôi" };

/** BYOK from the Chatbox (C-18): plug your own provider key; it is used before the workspace and system keys. */
export function MyKeys({ onClose }: { onClose: () => void }) {
  const ws = useWorkspaceId();
  const { workspace } = useSession();
  const queries = useQueryClient();
  const list = useQuery({ queryKey: ["connections", ws], queryFn: () => api.providers.listConnections({ workspaceId: ws }) });
  const [preset, setPreset] = useState(0);
  const [form, setForm] = useState({ name: "", endpoint: presets[0].endpoint, model: presets[0].model, apiKey: "", forWorkspace: false });
  const [tests, setTests] = useState<Record<string, TestConnectionResponse>>({});
  const canWorkspace = workspace?.role === "owner" || workspace?.role === "admin";
  const add = useMutation({
    mutationFn: () => {
      const p = presets[preset];
      return api.providers.createConnection({
        owner: form.forWorkspace ? ConnectionOwner.WORKSPACE : ConnectionOwner.USER, workspaceId: form.forWorkspace ? ws : "",
        name: form.name || p.label, type: p.type, protocol: p.type === ProviderType.TYPESAFE ? ProviderProtocol.DECISION : ProviderProtocol.CHAT,
        endpoint: form.endpoint, defaultModel: form.model, apiKey: form.apiKey,
      });
    },
    onSuccess: () => { setForm({ ...form, apiKey: "", name: "" }); void queries.invalidateQueries({ queryKey: ["connections"] }); },
  });
  const move = useMutation({
    mutationFn: ({ id, share }: { id: string; share: boolean }) =>
      api.providers.transferConnection({ connectionId: id, owner: share ? ConnectionOwner.WORKSPACE : ConnectionOwner.USER, workspaceId: share ? ws : "" }),
    onSettled: () => queries.invalidateQueries({ queryKey: ["connections"] }),
  });
  const remove = useMutation({ mutationFn: (id: string) => api.providers.deleteConnection({ connectionId: id }), onSettled: () => queries.invalidateQueries({ queryKey: ["connections"] }) });
  const test = useMutation({ mutationFn: (id: string) => api.providers.testConnection({ connectionId: id }), onSuccess: (r, id) => setTests((t) => ({ ...t, [id]: r })) });
  const pick = (i: number) => { setPreset(i); setForm({ ...form, endpoint: presets[i].endpoint, model: presets[i].model }); };
  const err = add.error ?? remove.error ?? test.error ?? move.error ?? list.error;
  return (
    <Sheet title={t("Key của tôi")} onClose={onClose}>
      <div className="space-y-4 text-sm">
        <p className="text-fg-muted">{t("Key của bạn được dùng trước key của workspace và hệ thống. Key được mã hoá, chỉ hiện 4 ký tự cuối.")}</p>
        <ErrorBox error={err ? errorMessage(err) : null} />
        <Connectors onUseKey={(label) => pick(Math.max(0, presets.findIndex((p) => p.label === label)))} />
        <McpClients />
        <div className="space-y-2 border-t border-line pt-3">
          {(list.data?.connections ?? []).map((c) => (
            <div key={c.id} className="rounded-lg border border-line p-2">
              <div className="flex items-center gap-2">
                <span className="flex-1 font-medium">{c.name}</span>
                <Badge tone={c.owner === ConnectionOwner.USER ? "violet" : "slate"}>{t(ownerLabel[c.owner])}</Badge>
              </div>
              <div className="mono text-xs text-fg-muted">{c.defaultModel} · {c.keyHint}</div>
              {tests[c.id] && <div className={tests[c.id].ok ? "text-xs text-success" : "text-xs text-danger"}>{tests[c.id].ok ? t("Hoạt động") : tests[c.id].code} · {tests[c.id].message}</div>}
              {c.owner === ConnectionOwner.USER && (
                <div className="mt-1 flex gap-2">
                  <button className="btn-ghost px-2 py-0.5 text-xs" disabled={test.isPending} onClick={() => test.mutate(c.id)}>{t("Kiểm tra")}</button>
                  {canWorkspace && c.type !== ProviderType.GITHUB_COPILOT && (
                    <button className="btn-ghost px-2 py-0.5 text-xs" disabled={move.isPending} onClick={() => move.mutate({ id: c.id, share: true })}>{t("Dùng chung cho workspace")}</button>
                  )}
                  <button className="btn-ghost px-2 py-0.5 text-xs text-danger" onClick={() => confirm(t("Xoá {name}?", { name: c.name })) && remove.mutate(c.id)}>{t("Xoá")}</button>
                </div>
              )}
              {c.owner === ConnectionOwner.WORKSPACE && canWorkspace && (
                <div className="mt-1 flex gap-2">
                  <button className="btn-ghost px-2 py-0.5 text-xs" disabled={move.isPending}
                    onClick={() => confirm(t("Chỉ mình bạn dùng {name}; các thành viên khác sẽ không dùng được nữa. Tiếp tục?", { name: c.name })) && move.mutate({ id: c.id, share: false })}>{t("Chỉ mình tôi dùng")}</button>
                </div>
              )}
            </div>
          ))}
          {list.data && list.data.connections.length === 0 && <div className="text-fg-subtle">{t("Chưa có key riêng — đang dùng model mặc định của hệ thống.")}</div>}
        </div>
        <div className="space-y-2 border-t border-line pt-3">
          <div className="font-medium">{t("Cắm provider")}</div>
          <Field label={t("Nhà cung cấp")}><select className="input" value={preset} onChange={(e) => pick(Number(e.target.value))}>{presets.map((p, i) => <option key={p.label} value={i}>{p.label}</option>)}</select></Field>
          <Field label="Endpoint"><input className="input mono" value={form.endpoint} onChange={(e) => setForm({ ...form, endpoint: e.target.value })} /></Field>
          <Field label="Model"><input className="input mono" value={form.model} onChange={(e) => setForm({ ...form, model: e.target.value })} placeholder={t("tên model")} /></Field>
          <Field label="API key"><input className="input mono" type="password" autoComplete="off" value={form.apiKey} onChange={(e) => setForm({ ...form, apiKey: e.target.value })} /></Field>
          <Field label={t("Tên (tuỳ chọn)")}><input className="input" value={form.name} onChange={(e) => setForm({ ...form, name: e.target.value })} /></Field>
          {canWorkspace && <label className="flex items-center gap-2"><input type="checkbox" checked={form.forWorkspace} onChange={(e) => setForm({ ...form, forWorkspace: e.target.checked })} /> {t("Dùng chung cho cả workspace")}</label>}
          <button className="btn-primary" disabled={!form.apiKey || !form.model || add.isPending} onClick={() => add.mutate()}>{t("Thêm key")}</button>
        </div>
      </div>
    </Sheet>
  );
}
