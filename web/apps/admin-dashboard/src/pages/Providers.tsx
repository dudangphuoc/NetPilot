import { useState } from "react";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { api, errorMessage, ConnectionOwner, ProviderProtocol, ProviderType, type Connection, type TestConnectionResponse } from "@copilot/client";
import { Badge, Card, Empty, ErrorBox, Field, PageHeader, Sheet, Skeleton, t, locale } from "@copilot/ui";
import { useSession, useWorkspaceId } from "@copilot/ui";

const ownerLabel: Record<number, string> = { [ConnectionOwner.INSTANCE]: "instance", [ConnectionOwner.WORKSPACE]: "workspace", [ConnectionOwner.USER]: "cá nhân" };
const typeLabel: Record<number, string> = { [ProviderType.OPENAI_COMPATIBLE]: "OpenAI-compatible", [ProviderType.ANTHROPIC]: "Anthropic", [ProviderType.DEEPSEEK]: "DeepSeek", [ProviderType.TYPESAFE]: "TypeSafe" };

/** S-07: connections (key hint only), test, rotate, models, BYOK policy, usage. */
export function Providers() {
  const ws = useWorkspaceId();
  const q = useQuery({ queryKey: ["connections", ws], queryFn: () => api.providers.listConnections({ workspaceId: ws }) });
  const [adding, setAdding] = useState(false);
  const [open, setOpen] = useState<Connection | null>(null);
  return (
    <>
      <PageHeader title="Providers & key" actions={<button className="btn-primary" onClick={() => setAdding(true)}>{t("Thêm connection")}</button>}>
        {t("Key chỉ đi vào, không bao giờ hiện lại (chỉ 4 ký tự cuối).")}
      </PageHeader>
      <ErrorBox error={q.error ? errorMessage(q.error) : null} />
      <ByokPolicy />
      <Card>
        {q.isLoading ? <Skeleton /> : (q.data?.connections.length ?? 0) === 0 ? <Empty>{t("Chưa có connection — chat sẽ báo PROVIDER_NO_ELIGIBLE_MODEL.")}</Empty> : (
          <table className="w-full text-sm">
            <thead className="text-left text-xs text-fg-muted"><tr><th className="pb-2">{t("Tên")}</th><th>{t("Chủ")}</th><th>{t("Giao thức")}</th><th>{t("Loại")}</th><th>{t("Model mặc định")}</th><th>Key</th></tr></thead>
            <tbody>
              {q.data!.connections.map((c) => (
                <tr key={c.id} className="cursor-pointer border-t border-line hover:bg-surface-2" onClick={() => setOpen(c)}>
                  <td className="py-1.5 font-medium">{c.name}</td>
                  <td><Badge tone={c.owner === ConnectionOwner.USER ? "violet" : c.owner === ConnectionOwner.WORKSPACE ? "sky" : "slate"}>{t(ownerLabel[c.owner])}</Badge></td>
                  <td>{c.protocol === ProviderProtocol.DECISION ? "decision" : "chat"}</td>
                  <td>{typeLabel[c.type]}</td>
                  <td className="mono text-xs">{c.defaultModel}</td>
                  <td className="mono text-xs">{c.keyHint}</td>
                </tr>
              ))}
            </tbody>
          </table>
        )}
      </Card>
      {adding && <AddConnection onClose={() => setAdding(false)} />}
      {open && <ConnectionSheet connection={open} onClose={() => setOpen(null)} />}
    </>
  );
}

function ByokPolicy() {
  const ws = useWorkspaceId();
  const [userKeys, setUserKeys] = useState(true);
  const [fallback, setFallback] = useState(true);
  const save = useMutation({ mutationFn: () => api.providers.setByokPolicy({ workspaceId: ws, allowUserKeys: userKeys, allowInstanceFallback: fallback }) });
  return (
    <Card title={t("Chính sách BYOK của workspace")} className="mb-4">
      <ErrorBox error={save.error ? errorMessage(save.error) : null} />
      <div className="flex flex-wrap items-center gap-4 text-sm">
        <label className="flex items-center gap-2"><input type="checkbox" checked={userKeys} onChange={(e) => setUserKeys(e.target.checked)} /> {t("Cho thành viên dùng key cá nhân")}</label>
        <label className="flex items-center gap-2"><input type="checkbox" checked={fallback} onChange={(e) => setFallback(e.target.checked)} /> {t("Rơi về key instance khi workspace không có")}</label>
        <button className="btn-ghost" onClick={() => save.mutate()} disabled={save.isPending}>{save.isSuccess ? t("Đã lưu") : t("Lưu")}</button>
      </div>
    </Card>
  );
}

function AddConnection({ onClose }: { onClose: () => void }) {
  const ws = useWorkspaceId();
  const { me } = useSession();
  const queries = useQueryClient();
  const [form, setForm] = useState({ owner: ConnectionOwner.WORKSPACE, type: ProviderType.OPENAI_COMPATIBLE, name: "", endpoint: "http://172.31.90.20:11434/v1", apiKey: "", model: "qwen3:8b" });
  const set = (k: keyof typeof form) => (e: React.ChangeEvent<HTMLInputElement | HTMLSelectElement>) =>
    setForm({ ...form, [k]: k === "owner" || k === "type" ? Number(e.target.value) : e.target.value });
  const create = useMutation({
    mutationFn: () => api.providers.createConnection({
      owner: form.owner, workspaceId: form.owner === ConnectionOwner.WORKSPACE ? ws : "", name: form.name, endpoint: form.endpoint, apiKey: form.apiKey, defaultModel: form.model,
      type: form.type, protocol: form.type === ProviderType.TYPESAFE ? ProviderProtocol.DECISION : ProviderProtocol.CHAT,
    }),
    onSuccess: () => { queries.invalidateQueries({ queryKey: ["connections"] }); onClose(); },
  });
  const presets: Record<number, [string, string]> = {
    [ProviderType.OPENAI_COMPATIBLE]: ["http://172.31.90.20:11434/v1", "qwen3:8b"],
    [ProviderType.ANTHROPIC]: ["https://api.anthropic.com", "claude-sonnet-4-5"],
    [ProviderType.DEEPSEEK]: ["https://api.deepseek.com", "deepseek-flash"],
    [ProviderType.TYPESAFE]: ["https://api.typesafe.ai", "jev-latest"],
  };
  return (
    <Sheet title={t("Thêm connection")} onClose={onClose}>
      <div className="space-y-3">
        <ErrorBox error={create.error ? errorMessage(create.error) : null} />
        <Field label={t("Chủ key")}><select className="input" value={form.owner} onChange={set("owner")}>
          <option value={ConnectionOwner.WORKSPACE}>Workspace</option>
          <option value={ConnectionOwner.USER}>{t("Cá nhân (chỉ tôi)")}</option>
          {me.isInstanceAdmin && <option value={ConnectionOwner.INSTANCE}>Instance</option>}
        </select></Field>
        <Field label={t("Loại")}><select className="input" value={form.type} onChange={(e) => { const t = Number(e.target.value); setForm({ ...form, type: t, endpoint: presets[t][0], model: presets[t][1] }); }}>
          {Object.entries(typeLabel).map(([k, v]) => <option key={k} value={k}>{v}{Number(k) === ProviderType.TYPESAFE ? " (decision)" : ""}</option>)}
        </select></Field>
        <Field label={t("Tên")}><input className="input" value={form.name} onChange={set("name")} /></Field>
        <Field label="Endpoint"><input className="input mono" value={form.endpoint} onChange={set("endpoint")} /></Field>
        <Field label="API key"><input className="input mono" type="password" autoComplete="off" value={form.apiKey} onChange={set("apiKey")} /></Field>
        <Field label={t("Model mặc định")}><input className="input mono" value={form.model} onChange={set("model")} /></Field>
        <button className="btn-primary" disabled={create.isPending} onClick={() => create.mutate()}>{t("Thêm")}</button>
      </div>
    </Sheet>
  );
}

/** C-49: move the connection between instance, this workspace and the caller; narrowing the scope asks first. */
function TransferCard({ connection: c, onDone }: { connection: Connection; onDone: () => void }) {
  const ws = useWorkspaceId();
  const { me } = useSession();
  const queries = useQueryClient();
  const [owner, setOwner] = useState<ConnectionOwner>(c.owner);
  const move = useMutation({
    mutationFn: () => api.providers.transferConnection({ connectionId: c.id, owner, workspaceId: owner === ConnectionOwner.WORKSPACE ? ws : "" }),
    onSuccess: () => { void queries.invalidateQueries({ queryKey: ["connections"] }); onDone(); },
  });
  const rank = (o: ConnectionOwner) => (o === ConnectionOwner.INSTANCE ? 2 : o === ConnectionOwner.WORKSPACE ? 1 : 0);
  const same = owner === c.owner && (owner !== ConnectionOwner.WORKSPACE || c.workspaceId === ws);
  const go = () => {
    if (rank(owner) < rank(c.owner) && !confirm(t("Thu hẹp phạm vi: những người đang dùng {name} qua phạm vi cũ sẽ không dùng được nữa. Tiếp tục?", { name: c.name }))) return;
    move.mutate();
  };
  if (c.type === ProviderType.GITHUB_COPILOT) return null;
  return (
    <Card title={t("Phạm vi sử dụng")}>
      <ErrorBox error={move.error ? errorMessage(move.error) : null} />
      <div className="flex gap-2">
        <select className="input" value={owner} onChange={(e) => setOwner(Number(e.target.value) as ConnectionOwner)}>
          {me.isInstanceAdmin && <option value={ConnectionOwner.INSTANCE}>{t("Toàn hệ thống (mọi workspace)")}</option>}
          <option value={ConnectionOwner.WORKSPACE}>{t("Workspace hiện tại")}</option>
          <option value={ConnectionOwner.USER}>{t("Cá nhân (chỉ tôi)")}</option>
        </select>
        <button className="btn-primary" disabled={same || move.isPending} onClick={go}>{t("Chuyển")}</button>
      </div>
      <p className="mt-1 text-xs text-fg-muted">{t("Key, model, giá và lịch sử usage giữ nguyên; có hiệu lực từ lượt chat kế tiếp.")}</p>
    </Card>
  );
}

function ConnectionSheet({ connection: c, onClose }: { connection: Connection; onClose: () => void }) {
  const queries = useQueryClient();
  const [key, setKey] = useState("");
  const [model, setModel] = useState({ model: "", tier: "standard", maxStateTokens: 0, rpmLimit: 0, inputPrice: "", outputPrice: "" });
  const [test, setTest] = useState<TestConnectionResponse | null>(null);
  const run = useMutation({ mutationFn: () => api.providers.testConnection({ connectionId: c.id }), onSuccess: setTest });
  const rotate = useMutation({ mutationFn: () => api.providers.rotateConnectionKey({ connectionId: c.id, apiKey: key }), onSuccess: () => { setKey(""); queries.invalidateQueries({ queryKey: ["connections"] }); } });
  const remove = useMutation({ mutationFn: () => api.providers.deleteConnection({ connectionId: c.id }), onSuccess: () => { queries.invalidateQueries({ queryKey: ["connections"] }); onClose(); } });
  const upsert = useMutation({
    mutationFn: () => api.providers.upsertModel({
      connectionId: c.id, model: model.model, tier: model.tier, maxStateTokens: model.maxStateTokens, rpmLimit: model.rpmLimit, available: true,
      inputPrice: model.inputPrice === "" ? undefined : Number(model.inputPrice), outputPrice: model.outputPrice === "" ? undefined : Number(model.outputPrice),
    }),
  });
  const usage = useQuery({ queryKey: ["usage", c.id], queryFn: () => api.providers.listUsage({ connectionId: c.id }) });
  const err = [run, rotate, remove, upsert].map((m) => m.error).find(Boolean);
  const total = (usage.data?.minutes ?? []).reduce((s, m) => ({ req: s.req + m.requests, err: s.err + m.errors, tok: s.tok + Number(m.inputTokens + m.outputTokens) }), { req: 0, err: 0, tok: 0 });
  return (
    <Sheet title={c.name} onClose={onClose}>
      <div className="space-y-4 text-sm">
        <ErrorBox error={err ? errorMessage(err) : null} />
        <div className="mono text-xs text-fg-muted">{c.endpoint} · {c.defaultModel} · key {c.keyHint}</div>
        <Card title={t("Kiểm tra key")}>
          <button className="btn-ghost" disabled={run.isPending} onClick={() => run.mutate()}>{run.isPending ? t("Đang gọi…") : "Test"}</button>
          {test && <div className={test.ok ? "mt-2 text-success" : "mt-2 text-danger"}>{test.ok ? "OK" : test.code} · {test.message} · {String(test.latencyMs)} ms</div>}
        </Card>
        <TransferCard connection={c} onDone={onClose} />
        <Card title={t("Xoay key")}><div className="flex gap-2"><input className="input mono" type="password" autoComplete="off" value={key} onChange={(e) => setKey(e.target.value)} placeholder={t("key mới")} /><button className="btn-primary" disabled={!key || rotate.isPending} onClick={() => rotate.mutate()}>{t("Xoay")}</button></div></Card>
        <Card title={t("Model theo tier")}>
          <div className="grid grid-cols-2 gap-2">
            <Field label="Model"><input className="input mono" value={model.model} onChange={(e) => setModel({ ...model, model: e.target.value })} /></Field>
            <Field label="Tier"><select className="input" value={model.tier} onChange={(e) => setModel({ ...model, tier: e.target.value })}>{["cheap", "standard", "reasoning", "decision"].map((t) => <option key={t}>{t}</option>)}</select></Field>
            <Field label={t("RPM (0 = không giới hạn)")}><input className="input" type="number" value={model.rpmLimit} onChange={(e) => setModel({ ...model, rpmLimit: Number(e.target.value) })} /></Field>
            <Field label="Max state tokens (decision)"><input className="input" type="number" value={model.maxStateTokens} onChange={(e) => setModel({ ...model, maxStateTokens: Number(e.target.value) })} /></Field>
            <Field label={t("Giá vào (USD / 1M token)")}><input className="input" type="number" min={0} step="0.01" placeholder={t("chưa đặt")} value={model.inputPrice} onChange={(e) => setModel({ ...model, inputPrice: e.target.value })} /></Field>
            <Field label={t("Giá ra (USD / 1M token)")}><input className="input" type="number" min={0} step="0.01" placeholder={t("chưa đặt")} value={model.outputPrice} onChange={(e) => setModel({ ...model, outputPrice: e.target.value })} /></Field>
          </div>
          <p className="mt-1 text-xs text-fg-muted">{t("Có giá thì mỗi lần gọi model được tính chi phí; chưa đặt giá thì chi phí hiện —.")}</p>
          <button className="btn-ghost mt-2" disabled={!model.model} onClick={() => upsert.mutate()}>{upsert.isSuccess ? t("Đã lưu") : t("Lưu model")}</button>
        </Card>
        <Card title={t("Usage (mọi thời điểm)")}><div>{t("{req} request · {err} lỗi · {tok} token", { req: total.req, err: total.err, tok: total.tok.toLocaleString(locale()) })}</div></Card>
        <button className="btn-danger" onClick={() => confirm(t("Xoá connection {name}?", { name: c.name })) && remove.mutate()}>{t("Xoá connection")}</button>
      </div>
    </Sheet>
  );
}
