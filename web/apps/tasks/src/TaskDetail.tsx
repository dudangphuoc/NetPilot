import { Link } from "@tanstack/react-router";
import { useQuery } from "@tanstack/react-query";
import { X } from "lucide-react";
import { api, errorMessage } from "@copilot/client";
import { ErrorBox, RelTime, Skeleton, t, useWorkspaceId } from "@copilot/ui";
import { TaskForm } from "./TaskForm";
import { TaskEvents } from "./TaskEvents";
import { TaskJournal } from "./TaskJournal";
import { ChatWidget } from "./ChatWidget";
import { TaskPrs } from "./TaskPrs";
import { TaskReleases } from "./TaskReleases";
import { TaskConflicts } from "./TaskConflicts";
import { TaskJira } from "./TaskJira";
import { TaskFields } from "./TaskFields";
import { useProject } from "./ProjectScope";
import { readStored, viewKey } from "./taskData";

export function TaskDetail({ itemId }: { itemId: string }) {
  const ws = useWorkspaceId();
  const project = useProject();
  const viewId = readStored(viewKey(project.id));
  const item = useQuery({ queryKey: ["task-item", ws, itemId], queryFn: () => api.tasks.getTaskItem({ workspaceId: ws, id: itemId }), enabled: !!ws });
  const row = item.data?.item;
  return (
    <div className="flex min-h-0 flex-1">
      <div className="min-w-0 flex-1 overflow-y-auto p-4">
        <div className="mb-2 flex justify-end">
          {viewId
            ? <Link to="/p/$projectId/v/$viewId" params={{ projectId: project.id, viewId }} className="btn-ghost px-2" aria-label={t("Đóng")}><X size={16} /></Link>
            : <Link to="/p/$projectId" params={{ projectId: project.id }} className="btn-ghost px-2" aria-label={t("Đóng")}><X size={16} /></Link>}
        </div>
        <ErrorBox error={item.error ? errorMessage(item.error) : null} />
        {item.isLoading ? <Skeleton rows={8} /> : row && (
          <>
            <div className="mb-4">
              <div className="mono text-xs text-fg-muted">{row.key} · v{row.version}</div>
              <h1 className="text-lg font-semibold">{row.title}</h1>
              <div className="text-xs text-fg-subtle">{t("Cập nhật")} <RelTime at={row.updatedAt} /></div>
              {row.deletedRemoteAt && <div className="mt-2 rounded-md border border-line bg-surface-2 px-3 py-2 text-xs text-danger">{t("Issue gốc đã bị xoá ở hệ thống nguồn; task được giữ lại.")}</div>}
            </div>
            <TaskConflicts itemId={row.id} onResolved={() => void item.refetch()} />
            <TaskJira itemId={row.id} boardStatus={row.status} boardCategory={row.statusCategory} onChanged={() => void item.refetch()} />
            <TaskForm key={`${row.id}:${row.version}`} item={row} onReload={() => void item.refetch()} />
            <TaskFields item={row} projectId={project.id} />
            <TaskPrs itemId={row.id} />
            <TaskReleases itemId={row.id} />
            <TaskJournal itemId={row.id} />
            <TaskEvents itemId={row.id} version={row.version} />
          </>
        )}
      </div>
      {row && <ChatWidget task={{ id: row.id, key: row.key, title: row.title, status: row.status, description: row.description, version: row.version }} />}
    </div>
  );
}
