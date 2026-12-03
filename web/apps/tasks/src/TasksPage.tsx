import { TaskList } from "./TaskList";
import { TaskDetail } from "./TaskDetail";
import { JiraToolbar } from "./JiraImport";
import { cx } from "@copilot/ui";

export function TasksPage({ itemId, viewId }: { itemId?: string; viewId?: string }) {
  return (
    <div className="flex min-h-0 flex-1">
      <section className={cx("min-h-0 min-w-0 flex-1 flex-col overflow-hidden", itemId ? "hidden xl:flex" : "flex")}>
        <JiraToolbar />
        <TaskList viewId={viewId} activeId={itemId} />
      </section>
      {itemId && (
        <section className="flex min-h-0 w-full min-w-0 border-l border-line xl:w-[44rem] xl:shrink-0">
          <TaskDetail key={itemId} itemId={itemId} />
        </section>
      )}
    </div>
  );
}
