import { useQuery } from "@tanstack/react-query";
import { api, errorMessage } from "@copilot/client";
import { ErrorBox, Skeleton, useWorkspaceId } from "@copilot/ui";
import { ChatWidget, useChatOpen } from "./ChatWidget";
import { TaskComments } from "./TaskComments";
import { useProject } from "./ProjectScope";
import { useProjectCan } from "./projectCan";
import { TaskHeader } from "./task/TaskHeader";
import { TaskTitle } from "./task/TaskTitle";
import { TaskDescription } from "./task/TaskDescription";
import { TaskAttachments } from "./task/TaskAttachments";
import { TaskProperties } from "./task/TaskProperties";
import { TaskActivity } from "./task/TaskActivity";
import { TaskSideCards } from "./task/TaskSideCards";

export function TaskDetail({ itemId }: { itemId: string }) {
  const ws = useWorkspaceId();
  const project = useProject();
  const can = useProjectCan();
  const canWrite = can("tasks.write");
  const [chatOpen, toggleChat] = useChatOpen();
  const item = useQuery({ queryKey: ["task-item", ws, itemId], queryFn: () => api.tasks.getTaskItem({ workspaceId: ws, id: itemId }), enabled: !!ws });
  const row = item.data?.item;
  const reload = () => void item.refetch();
  return (
    <div className="flex min-h-0 min-w-0 flex-1">
      <div className="@container min-h-0 min-w-0 flex-1 overflow-y-auto p-4">
        <div className="flex flex-col gap-4">
          <TaskHeader itemKey={row?.key ?? ""} chatOpen={chatOpen} onToggleChat={toggleChat} />
          <ErrorBox error={item.error ? errorMessage(item.error) : null} />
          {item.isLoading ? <Skeleton rows={8} /> : row && (
            <div className="grid items-start gap-4 @[40rem]:grid-cols-[minmax(0,1fr)_20rem]">
              <div className="flex min-w-0 flex-col gap-4">
                <TaskTitle key={`${row.id}:${row.version}`} item={row} canWrite={canWrite} />
                <TaskDescription item={row} canWrite={canWrite} />
                <TaskAttachments itemId={row.id} canWrite={canWrite} />
                <TaskComments itemId={row.id} canWrite={canWrite} />
                <TaskActivity itemId={row.id} version={row.version} canWrite={canWrite} />
              </div>
              <div className="flex min-w-0 flex-col gap-4">
                <TaskProperties item={row} projectId={project.id} canWrite={canWrite} />
                <TaskSideCards item={row} projectId={project.id} canWrite={canWrite} onChanged={reload} />
              </div>
            </div>
          )}
        </div>
      </div>
      {row && chatOpen && (
        <ChatWidget task={{ id: row.id, key: row.key, title: row.title, status: row.status, description: row.description, version: row.version }} onClose={toggleChat} />
      )}
    </div>
  );
}
