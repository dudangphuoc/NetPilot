import { useEffect, useState } from "react";
import { useQuery } from "@tanstack/react-query";
import { api, errorMessage } from "@copilot/client";
import { ErrorBox, Sheet, Skeleton, t, useWorkspaceId } from "@copilot/ui";
import { ChatWidget, useChatOpen } from "./ChatWidget";
import { TaskComments } from "./TaskComments";
import { useProject } from "./ProjectScope";
import { useProjectCan } from "./projectCan";
import { TaskHeader } from "./task/TaskHeader";
import { TaskTitle } from "./task/TaskTitle";
import { TaskChips } from "./task/TaskChips";
import { TaskDescription } from "./task/TaskDescription";
import { TaskAttachments } from "./task/TaskAttachments";
import { TaskProperties } from "./task/TaskProperties";
import { TaskSideCards } from "./task/TaskSideCards";
import { TaskDevPanel } from "./task/TaskDevPanel";
import { runPixelCheck } from "./task/pixelCheck";

export function TaskDetail({ itemId, full }: { itemId: string; full?: boolean }) {
  const ws = useWorkspaceId();
  const project = useProject();
  const can = useProjectCan();
  const canWrite = can("tasks.write");
  const [chatOpen, toggleChat] = useChatOpen();
  const [propsOpen, setPropsOpen] = useState(false);
  const item = useQuery({ queryKey: ["task-item", ws, itemId], queryFn: () => api.tasks.getTaskItem({ workspaceId: ws, id: itemId }), enabled: !!ws });
  const row = item.data?.item;
  const reload = () => void item.refetch();
  const loaded = !!row;
  useEffect(() => {
    if (!loaded || new URLSearchParams(window.location.search).get("pixelcheck") !== "1") return;
    let timer = setTimeout(() => runPixelCheck(), 1500);
    const again = () => { clearTimeout(timer); timer = setTimeout(() => runPixelCheck(), 500); };
    window.addEventListener("resize", again);
    return () => { clearTimeout(timer); window.removeEventListener("resize", again); };
  }, [loaded]);
  return (
    <div className="flex min-h-0 min-w-0 flex-1">
      <div className="@container page min-w-0">
        <div className="page-body">
          <TaskHeader itemId={row?.id ?? ""} itemKey={row?.key ?? ""} canDelete={canWrite} chatOpen={chatOpen} onToggleChat={toggleChat}
            full={full} propsOpen={propsOpen} onToggleProps={() => setPropsOpen((v) => !v)} />
          <ErrorBox error={item.error ? errorMessage(item.error) : null} />
          {item.isLoading ? <Skeleton rows={8} /> : row && (
            <div className="flex min-w-0 flex-col gap-4">
              <div className="flex min-w-0 flex-col gap-2">
                <TaskTitle key={`${row.id}:${row.version}`} item={row} canWrite={canWrite} />
                <TaskChips item={row} projectId={project.id} onOpen={() => setPropsOpen(true)} />
              </div>
              <div data-pc="left" className="flex min-w-0 flex-col gap-4">
                <TaskDescription item={row} canWrite={canWrite} />
                <TaskDevPanel itemId={row.id} />
                {full && <TaskAttachments itemId={row.id} canWrite={canWrite} />}
                {full && <TaskSideCards item={row} projectId={project.id} canWrite={canWrite} onChanged={reload} />}
                <TaskComments itemId={row.id} version={row.version} canWrite={canWrite} />
              </div>
            </div>
          )}
        </div>
      </div>
      {row && propsOpen && (
        <Sheet title={t("Thuộc tính")} subtitle={row.key} onClose={() => setPropsOpen(false)}>
          <TaskProperties item={row} projectId={project.id} bare />
        </Sheet>
      )}
      {row && chatOpen && (
        <ChatWidget task={{ id: row.id, key: row.key, title: row.title, status: row.status, description: row.description, version: row.version }} onClose={toggleChat} />
      )}
    </div>
  );
}
