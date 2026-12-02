import { useState } from "react";
import { useQuery } from "@tanstack/react-query";
import { api, errorMessage, type ContextItem } from "@copilot/client";
import { Badge, Empty, ErrorBox, RelTime, Skeleton, t, useWorkspaceId } from "@copilot/ui";
import { usePeople } from "../runView";

function VersionContent({ id, version, canRestore, restoring, onRestore }: { id: string; version: number; canRestore: boolean; restoring: boolean; onRestore: (content: string) => void }) {
  const q = useQuery({ queryKey: ["context-item", id, version], queryFn: () => api.context.getContextItem({ id, version }) });
  if (q.error) return <ErrorBox error={errorMessage(q.error)} />;
  if (!q.data?.item) return <Skeleton rows={2} />;
  const content = q.data.item.content;
  return (
    <div className="mt-2 space-y-2">
      <pre className="max-h-64 overflow-auto whitespace-pre-wrap break-words rounded-md bg-surface-2 p-2 text-xs mono">{content}</pre>
      {canRestore && <button className="btn-ghost px-2 py-0.5 text-xs" disabled={restoring} onClick={() => onRestore(content)}>{t("Khôi phục bản này")}</button>}
    </div>
  );
}

export function ContextVersions({ item, canRestore, restoring, onRestore }: { item: ContextItem; canRestore: boolean; restoring: boolean; onRestore: (content: string) => void }) {
  const ws = useWorkspaceId();
  const people = usePeople(ws);
  const [open, setOpen] = useState<number | null>(null);
  const q = useQuery({ queryKey: ["context-versions", item.id], queryFn: () => api.context.listContextItemVersions({ id: item.id }) });
  if (q.error) return <ErrorBox error={errorMessage(q.error)} />;
  if (q.isLoading) return <Skeleton rows={2} />;
  const versions = q.data?.versions ?? [];
  if (versions.length === 0) return <Empty>{t("Chưa có phiên bản nào được giữ.")}</Empty>;
  return (
    <ul className="mt-2 space-y-1">
      {versions.map((v) => (
        <li key={v.version} className="rounded-md border border-line px-3 py-2 text-sm">
          <div className="flex flex-wrap items-center gap-2">
            <Badge tone={v.version === item.version ? "emerald" : "slate"}>v{v.version}</Badge>
            {v.version === item.version && <span className="text-xs text-fg-muted">{t("hiện tại")}</span>}
            <span className="mono text-xs text-fg-subtle">{v.contentSha256.slice(0, 12)}</span>
            <span className="min-w-0 text-xs text-fg-muted break-words">{people.get(v.createdBy)?.name ?? (v.createdBy ? v.createdBy.slice(0, 8) : "")}</span>
            <span className="text-xs text-fg-muted"><RelTime at={v.createdAt} /></span>
            {v.version !== item.version && (
              <button className="btn-ghost ml-auto px-2 py-0.5 text-xs" onClick={() => setOpen(open === v.version ? null : v.version)}>{open === v.version ? t("Ẩn") : t("Xem")}</button>
            )}
          </div>
          {open === v.version && <VersionContent id={item.id} version={v.version} canRestore={canRestore} restoring={restoring} onRestore={onRestore} />}
        </li>
      ))}
    </ul>
  );
}
