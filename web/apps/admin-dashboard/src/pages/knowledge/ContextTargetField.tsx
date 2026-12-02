import { useQuery } from "@tanstack/react-query";
import { api, errorMessage, type ContextPack } from "@copilot/client";
import { ErrorBox, Field, t, useSession } from "@copilot/ui";
import { connectorLayer, layerLabel, packLabel } from "./ContextFormat";

function targetPacks(packs: ContextPack[], scope: string, workspaceId: string, userId: string): ContextPack[] {
  const layer = connectorLayer(scope);
  return packs.filter((p) => p.layer === layer && p.editable
    && (layer === "shared" || p.workspaceId === workspaceId)
    && (layer !== "personal" || p.ownerUserId === userId));
}

export function ContextTargetField({ target, packId, scope, workspaceId, locked, onTarget, onPack }: {
  target: string; packId: string; scope: string; workspaceId: string; locked: boolean; onTarget: (target: string) => void; onPack: (id: string) => void;
}) {
  const { me } = useSession();
  const context = target === "context";
  const list = useQuery({ queryKey: ["context-packs", workspaceId], queryFn: () => api.context.listContextPacks({ workspaceId }), enabled: context });
  const all = list.data?.packs ?? [];
  const packs = locked ? all.filter((p) => p.id === packId) : targetPacks(all, scope, workspaceId, me.userId);
  const layer = layerLabel(connectorLayer(scope));
  return (
    <>
      <div className="grid gap-3 sm:grid-cols-2">
        <Field label={t("Đích")}>
          <select className="input" value={context ? "context" : "sources"} disabled={locked} onChange={(e) => onTarget(e.target.value)}>
            <option value="sources">{t("Nguồn tri thức")}</option>
            <option value="context">{t("Context pack")}</option>
          </select>
        </Field>
        {context && (
          <Field label={t("Pack (lớp {layer})", { layer })}>
            <select className="input" value={packId} disabled={locked || list.isLoading} onChange={(e) => onPack(e.target.value)}>
              {!locked && <option value="">{list.isLoading ? t("Đang tải…") : t("Chọn pack…")}</option>}
              {locked && packs.length === 0 && <option value={packId}>{packId.slice(0, 8)}</option>}
              {packs.map((p) => <option key={p.id} value={p.id}>{packLabel(p)}</option>)}
            </select>
          </Field>
        )}
      </div>
      {context && <ErrorBox error={list.error ? errorMessage(list.error) : null} />}
      {context && !locked && !list.isLoading && packs.length === 0 && (
        <p className="-mt-2 text-xs text-warning">{t("Chưa có pack lớp {layer} mà bạn sửa được; tạo pack ở tab Ngữ cảnh trước.", { layer })}</p>
      )}
      {context && <p className="-mt-2 text-xs text-fg-muted">{t("Tệp Markdown và text thành item của pack (đường dẫn = id ở nguồn); tệp loại khác bị bỏ qua. Phạm vi connector phải khớp lớp của pack.")}</p>}
    </>
  );
}
