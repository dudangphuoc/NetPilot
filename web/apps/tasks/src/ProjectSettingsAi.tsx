import { useState } from "react";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { api, ConnectionOwner, errorMessage, ProviderProtocol, ProviderType, type Connection, type ProjectAi } from "@copilot/client";
import { Badge, Card, Empty, ErrorBox, Field, Skeleton, t } from "@copilot/ui";
import { useProject } from "./ProjectScope";

const types = [
  { value: ProviderType.OPENAI_COMPATIBLE, label: "OpenAI-compatible", endpoint: "https://api.openai.com/v1" },
  { value: ProviderType.ANTHROPIC, label: "Anthropic", endpoint: "https://api.anthropic.com" },
];

function useConnections(workspaceId: string) {
  return useQuery({
    queryKey: ["project-connections", workspaceId],
    queryFn: async () => (await api.providers.listConnections({ workspaceId })).connections
      .filter((c) => c.owner === ConnectionOwner.WORKSPACE && c.workspaceId === workspaceId && c.protocol === ProviderProtocol.CHAT),
  });
}

export function ProjectSettingsAi() {
  const project = useProject();
  const connections = useConnections(project.workspaceId);
  const ai = useQuery({ queryKey: ["project-ai", project.id], queryFn: async () => (await api.tasks.getProjectAi({ projectId: project.id })).ai });
  const rows = connections.data ?? [];
  return <>
    <Card title={t("Provider AI của project")}>
      <div className="mb-3 text-xs text-fg-muted">{t("BOT, soạn release, báo cáo và review của project gọi model qua kết nối chọn ở đây. Khoá được niêm phong và chỉ project này dùng.")}</div>
      <ErrorBox error={ai.error ? errorMessage(ai.error) : null} />
      {ai.isLoading || connections.isLoading ? <Skeleton rows={2} /> : <AiChoice key={`${ai.data?.connectionId}:${ai.data?.model}`} saved={ai.data} connections={rows} />}
    </Card>
    <Card title={t("Kết nối")}>
      <ErrorBox error={connections.error ? errorMessage(connections.error) : null} />
      {rows.length === 0 ? <Empty>{t("Chưa có kết nối nào. Thêm một kết nối OpenAI-compatible hoặc Anthropic bên dưới.")}</Empty> : (
        <div className="divide-y divide-line">{rows.map((c) => <ConnectionRow key={c.id} connection={c} chosen={ai.data?.connectionId === c.id} />)}</div>
      )}
    </Card>
    <Card title={t("Thêm kết nối")}><NewConnection /></Card>
  </>;
}

function AiChoice({ saved, connections }: { saved?: ProjectAi; connections: Connection[] }) {
  const project = useProject();
  const queries = useQueryClient();
  const [connectionId, setConnectionId] = useState(saved?.connectionId ?? "");
  const [model, setModel] = useState(saved?.model ?? "");
  const models = useQuery({ queryKey: ["project-models", project.workspaceId], queryFn: () => api.providers.listMyModels({ workspaceId: project.workspaceId }) });
  const chosen = connections.find((c) => c.id === connectionId);
  const suggestions = (models.data?.models ?? []).filter((m) => m.owner === "workspace" && m.connection === chosen?.name).map((m) => m.model);
  const save = useMutation({
    mutationFn: () => api.tasks.setProjectAi({ projectId: project.id, connectionId, model: model.trim() }),
    onSuccess: (r) => queries.setQueryData(["project-ai", project.id], r.ai),
  });
  return (
    <form className="space-y-3 text-sm" onSubmit={(e) => { e.preventDefault(); save.mutate(); }}>
      <div className="grid gap-3 sm:grid-cols-2">
        <Field label={t("Kết nối")}>
          <select className="input" value={connectionId} onChange={(e) => { setConnectionId(e.target.value); setModel(""); }}>
            <option value="">{t("Chưa chọn")}</option>
            {connections.map((c) => <option key={c.id} value={c.id}>{c.name}</option>)}
          </select>
        </Field>
        <Field label={t("Model (trống = model mặc định của kết nối)")}>
          <input className="input mono" list="project-model-list" value={model} placeholder={chosen?.defaultModel ?? ""} onChange={(e) => setModel(e.target.value)} disabled={!connectionId} />
          <datalist id="project-model-list">{suggestions.map((m) => <option key={m} value={m} />)}</datalist>
        </Field>
      </div>
      {!connectionId && <div className="text-xs text-fg-subtle">{t("Chưa chọn kết nối: BOT báo thiếu provider; người dùng gọi AI bằng khoá cá nhân của họ.")}</div>}
      <ErrorBox error={save.error ? errorMessage(save.error) : null} />
      {save.isSuccess && <div className="text-xs text-success">{t("Đã lưu.")}</div>}
      <div className="flex justify-end"><button className="btn-primary" disabled={save.isPending}>{t("Lưu")}</button></div>
    </form>
  );
}

function ConnectionRow({ connection: c, chosen }: { connection: Connection; chosen: boolean }) {
  const queries = useQueryClient();
  const test = useMutation({ mutationFn: () => api.providers.testConnection({ connectionId: c.id }) });
  const remove = useMutation({
    mutationFn: () => api.providers.deleteConnection({ connectionId: c.id }),
    onSuccess: () => void queries.invalidateQueries({ queryKey: ["project-connections", c.workspaceId] }),
  });
  const r = test.data;
  return (
    <div className="space-y-1 py-2 text-sm">
      <div className="flex flex-wrap items-center gap-2">
        <span className="min-w-0 flex-1 truncate"><span className="font-medium">{c.name}</span> <span className="mono text-xs text-fg-subtle">{c.endpoint} · {c.defaultModel} · {c.keyHint}</span></span>
        {chosen && <Badge tone="emerald">{t("Đang dùng")}</Badge>}
        <button className="btn-ghost text-xs" disabled={test.isPending} onClick={() => test.mutate()}>{t("Thử kết nối")}</button>
        {!chosen && <button className="btn-ghost text-xs text-danger" disabled={remove.isPending} onClick={() => remove.mutate()}>{t("Xoá")}</button>}
      </div>
      {r && <div className={r.ok ? "text-xs text-success" : "text-xs text-danger"}>{r.ok ? t("Kết nối được ({ms} ms).", { ms: Number(r.latencyMs) }) : `${r.code}: ${r.message}`}</div>}
      <ErrorBox error={test.error ? errorMessage(test.error) : remove.error ? errorMessage(remove.error) : null} />
    </div>
  );
}

function NewConnection() {
  const project = useProject();
  const queries = useQueryClient();
  const [type, setType] = useState<ProviderType>(ProviderType.OPENAI_COMPATIBLE);
  const [name, setName] = useState("");
  const [endpoint, setEndpoint] = useState(types[0].endpoint);
  const [key, setKey] = useState("");
  const [model, setModel] = useState("");
  const create = useMutation({
    mutationFn: () => api.providers.createConnection({
      owner: ConnectionOwner.WORKSPACE, workspaceId: project.workspaceId, name: name.trim(), protocol: ProviderProtocol.CHAT,
      type, endpoint: endpoint.trim(), apiKey: key, defaultModel: model.trim(),
    }),
    onSuccess: () => { setName(""); setKey(""); setModel(""); void queries.invalidateQueries({ queryKey: ["project-connections", project.workspaceId] }); },
  });
  const pick = (v: ProviderType) => { setType(v); setEndpoint(types.find((x) => x.value === v)?.endpoint ?? ""); };
  return (
    <form className="space-y-3 text-sm" autoComplete="off" onSubmit={(e) => { e.preventDefault(); create.mutate(); }}>
      <div className="grid gap-3 sm:grid-cols-2">
        <Field label={t("Loại")}>
          <select className="input" value={type} onChange={(e) => pick(Number(e.target.value) as ProviderType)}>
            {types.map((x) => <option key={x.value} value={x.value}>{x.label}</option>)}
          </select>
        </Field>
        <Field label={t("Tên kết nối")}><input className="input" value={name} onChange={(e) => setName(e.target.value)} maxLength={100} /></Field>
        <Field label={t("Endpoint")}><input className="input mono" value={endpoint} onChange={(e) => setEndpoint(e.target.value)} /></Field>
        <Field label={t("Model mặc định")}><input className="input mono" value={model} onChange={(e) => setModel(e.target.value)} /></Field>
      </div>
      <Field label={t("API key")}><input className="input mono" type="password" value={key} onChange={(e) => setKey(e.target.value)} autoComplete="new-password" /></Field>
      <ErrorBox error={create.error ? errorMessage(create.error) : null} />
      <div className="flex justify-end">
        <button className="btn-primary" disabled={!name.trim() || !endpoint.trim() || !key.trim() || !model.trim() || create.isPending}>{t("Thêm kết nối")}</button>
      </div>
    </form>
  );
}
