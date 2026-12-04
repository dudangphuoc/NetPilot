import type { TaskItem } from "@copilot/client";
import { TaskConflicts } from "../TaskConflicts";
import { TaskJira } from "../TaskJira";
import { TaskPrs } from "../TaskPrs";
import { TaskReleases } from "../TaskReleases";
import { SubIssues } from "../TaskFields";
import { TaskReleaseNote } from "./TaskReleaseNote";

export function TaskSideCards({ item, projectId, canWrite, onChanged }: { item: TaskItem; projectId: string; canWrite: boolean; onChanged: () => void }) {
  return (
    <>
      <TaskConflicts itemId={item.id} onResolved={onChanged} />
      <TaskJira itemId={item.id} boardStatus={item.status} boardCategory={item.statusCategory} onChanged={onChanged} />
      <SubIssues item={item} projectId={projectId} canWrite={canWrite} />
      <TaskPrs itemId={item.id} />
      <TaskReleases itemId={item.id} />
      <TaskReleaseNote itemId={item.id} canWrite={canWrite} />
    </>
  );
}
