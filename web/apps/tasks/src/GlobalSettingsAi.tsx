import { useState } from "react";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { api, ConnectionOwner, errorMessage, ProviderProtocol, type AiDefault, type Connection } from "@copilot/client";
import { Card, Empty, ErrorBox, Field, Skeleton, t } from "@copilot/ui";

export function GlobalSettingsAi() {
  const connections = useQuery({
    queryKey: ["global-ai-connections"],
    queryFn: async () => (await api.providers.listConnections({})).connections
      .filter((c) => c.owner === ConnectionOwner.INSTANCE && c.protocol === ProviderProtocol.CHAT),
  });
  const ai = useQuery({ queryKey: ["global-ai"], queryFn: async () => (await api.tasks.getAiDefault({})).ai });
  const rows = connections.data ?? [];
  return (
    <Card title={t("Provider AI mặc định")}>
      <ErrorBox error={ai.error ? errorMessage(ai.error) : connections.error ? errorMessage(connections.error) : null} />
      {ai.isLoading || connections.isLoading ? <Skeleton rows={2} /> : rows.length === 0
        ? <Empty>{t("Chưa có kết nối AI chung. Quản trị hệ thống thêm ở Admin Dashboard › Provider.")}</Empty>
        : <AiChoice key={`${ai.data?.connectionId}:${ai.data?.model}`} saved={ai.data} connections={rows} />}
    </Card>
  );
}

function AiChoice({ saved, connections }: { saved?: AiDefault; connections: Connection[] }) {
  const queries = useQueryClient();
  const [connectionId, setConnectionId] = useState(saved?.connectionId ?? "");
  const [model, setModel] = useState(saved?.model ?? "");
  const models = useQuery({ queryKey: ["global-ai-models"], queryFn: () => api.providers.listMyModels({}) });
  const chosen = connections.find((c) => c.id === connectionId);
  const suggestions = (models.data?.models ?? []).filter((m) => m.owner === "instance" && m.connection === chosen?.name).map((m) => m.model);
  const save = useMutation({
    mutationFn: () => api.tasks.setAiDefault({ connectionId, model: model.trim() }),
    onSuccess: (r) => queries.setQueryData(["global-ai"], r.ai),
  });
  return (
    <form className="space-y-3 text-sm" onSubmit={(e) => { e.preventDefault(); save.mutate(); }}>
      <div className="form-grid">
        <Field label={t("Kết nối")}>
          <select className="input" value={connectionId} onChange={(e) => { setConnectionId(e.target.value); setModel(""); }}>
            <option value="">{t("Chưa chọn")}</option>
            {connections.map((c) => <option key={c.id} value={c.id}>{c.name}</option>)}
          </select>
        </Field>
        <Field label={t("Model (trống = model mặc định của kết nối)")}>
          <input className="input mono" list="global-model-list" value={model} placeholder={chosen?.defaultModel ?? ""} onChange={(e) => setModel(e.target.value)} disabled={!connectionId} />
          <datalist id="global-model-list">{suggestions.map((m) => <option key={m} value={m} />)}</datalist>
        </Field>
      </div>
      <ErrorBox error={save.error ? errorMessage(save.error) : null} />
      {save.isSuccess && <div className="text-xs text-success">{t("Đã lưu.")}</div>}
      <div className="flex justify-end"><button className="btn-primary" disabled={save.isPending}>{t("Lưu")}</button></div>
    </form>
  );
}
