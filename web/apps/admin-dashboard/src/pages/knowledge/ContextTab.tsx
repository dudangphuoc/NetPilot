import { useState } from "react";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { api, errorMessage, type ContextPack } from "@copilot/client";
import { ConfirmDialog, ErrorBox, Skeleton, t, useCan, useSession, useWorkspaceId } from "@copilot/ui";
import { contextLayers, layerHint, layerLabel, type ContextLayer } from "./ContextFormat";
import { ContextItems } from "./ContextItems";
import { ContextPackForm } from "./ContextPackForm";
import { ContextPackList } from "./ContextPackList";
import { ContextPreview } from "./ContextPreview";
import { ContextSettingsCard } from "./ContextSettingsCard";

export function ContextTab() {
  const ws = useWorkspaceId();
  const { me } = useSession();
  const can = useCan();
  const queries = useQueryClient();
  const creatable: ContextLayer[] = [
    ...(me.isInstanceAdmin ? ["shared" as const] : []),
    ...(can("knowledge.manage") ? ["workspace" as const] : []),
    "personal",
  ];
  const list = useQuery({ queryKey: ["context-packs", ws], queryFn: () => api.context.listContextPacks({ workspaceId: ws }) });
  const packs = list.data?.packs ?? [];
  const [editing, setEditing] = useState<{ pack: ContextPack | null; layer: ContextLayer } | null>(null);
  const [openId, setOpenId] = useState<string | null>(null);
  const [removing, setRemoving] = useState<ContextPack | null>(null);
  const refresh = () => void queries.invalidateQueries({ queryKey: ["context-packs", ws] });
  const remove = useMutation({
    mutationFn: (p: ContextPack) => api.context.deleteContextPack({ id: p.id }),
    onSuccess: () => { setRemoving(null); refresh(); },
  });
  const open = openId ? packs.find((p) => p.id === openId) : undefined;
  if (open) return <ContextItems key={open.id} pack={open} onBack={() => { setOpenId(null); refresh(); }} />;
  return (
    <div className="space-y-4">
      <ErrorBox error={list.error ? errorMessage(list.error) : null} />
      <p className="text-xs text-fg-muted">{t("Ngữ cảnh làm việc là các tệp Markdown (kỹ năng, agent, hook, luật) mà chuyên gia và client MCP đọc được. Mục lục và tóm tắt được nạp vào lượt chạy theo ngân sách token; nội dung đầy đủ đọc bằng context_get.")}</p>
      {list.isLoading ? <div className="card"><Skeleton /></div> : contextLayers.map((layer) => (
        <ContextPackList key={layer} title={layerLabel(layer)} hint={layerHint(layer)} packs={packs.filter((p) => p.layer === layer)}
          canCreate={creatable.includes(layer)} onCreate={() => setEditing({ pack: null, layer })} onOpen={(p) => setOpenId(p.id)}
          onEdit={(p) => setEditing({ pack: p, layer: p.layer as ContextLayer })} onDelete={(p) => { remove.reset(); setRemoving(p); }} />
      ))}
      <div className="grid gap-4 lg:grid-cols-2">
        <ContextSettingsCard admin={me.isInstanceAdmin} />
        <ContextPreview />
      </div>
      {editing && (
        <ContextPackForm pack={editing.pack} layer={editing.layer} layers={creatable} onClose={() => setEditing(null)}
          onSaved={() => { setEditing(null); refresh(); }} />
      )}
      {removing && (
        <ConfirmDialog title={t("Xoá pack {name}?", { name: removing.name })} action={t("Xoá pack")} busy={remove.isPending}
          onClose={() => { setRemoving(null); remove.reset(); }} onConfirm={() => remove.mutate(removing)}>
          <div className="space-y-2">
            <ErrorBox error={remove.error ? errorMessage(remove.error) : null} />
            <p>{t("Pack và {n} item của nó bị xoá. Pack đang là đích của connector thì phải xoá connector trước.", { n: removing.items })}</p>
          </div>
        </ConfirmDialog>
      )}
    </div>
  );
}
