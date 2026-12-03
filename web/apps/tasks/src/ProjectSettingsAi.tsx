import { useState } from "react";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { api, ConnectionOwner, errorMessage, ProviderProtocol, type Connection, type ProjectAi } from "@copilot/client";
import { Card, Empty, ErrorBox, Field, Skeleton, t } from "@copilot/ui";
import { useProject } from "./ProjectScope";

function useConnections(workspaceId: string) {
  return useQuery({
    queryKey: ["project-connections", workspaceId],
    queryFn: async () => (await api.providers.listConnections({ workspaceId })).connections
      .filter((c) => c.owner === ConnectionOwner.INSTANCE && c.protocol === ProviderProtocol.CHAT),
  });
}

export function ProjectSettingsAi() {
  const project = useProject();
  const connections = useConnections(project.workspaceId);
  const ai = useQuery({ queryKey: ["project-ai", project.id], queryFn: async () => (await api.tasks.getProjectAi({ projectId: project.id })).ai });
  const rows = connections.data ?? [];
  return <>
    <Card title={t("Provider AI của project")}>
      <ErrorBox error={ai.error ? errorMessage(ai.error) : null} />
      <ErrorBox error={connections.error ? errorMessage(connections.error) : null} />
      {ai.isLoading || connections.isLoading ? <Skeleton rows={2} /> : rows.length === 0
        ? <Empty>{t("Chưa có kết nối AI chung. Quản trị hệ thống thêm ở Admin Dashboard › Provider.")}</Empty>
        : <AiChoice key={`${ai.data?.connectionId}:${ai.data?.model}`} saved={ai.data} connections={rows} />}
    </Card>
  </>;
}

function AiChoice({ saved, connections }: { saved?: ProjectAi; connections: Connection[] }) {
  const project = useProject();
  const queries = useQueryClient();
  const [connectionId, setConnectionId] = useState(saved?.connectionId ?? "");
  const [model, setModel] = useState(saved?.model ?? "");
  const models = useQuery({ queryKey: ["project-models", project.workspaceId], queryFn: () => api.providers.listMyModels({ workspaceId: project.workspaceId }) });
  const chosen = connections.find((c) => c.id === connectionId);
  const suggestions = (models.data?.models ?? []).filter((m) => m.owner === "instance" && m.connection === chosen?.name).map((m) => m.model);
  const save = useMutation({
    mutationFn: () => api.tasks.setProjectAi({ projectId: project.id, connectionId, model: model.trim() }),
    onSuccess: (r) => queries.setQueryData(["project-ai", project.id], r.ai),
  });
  return (
    <form className="space-y-3 text-sm" onSubmit={(e) => { e.preventDefault(); save.mutate(); }}>
      <div className="grid gap-2 sm:grid-cols-[minmax(0,1fr)_minmax(0,1fr)]">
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
      <ErrorBox error={save.error ? errorMessage(save.error) : null} />
      {save.isSuccess && <div className="text-xs text-success">{t("Đã lưu.")}</div>}
      <div className="flex justify-end"><button className="btn-primary" disabled={save.isPending}>{t("Lưu")}</button></div>
    </form>
  );
}
