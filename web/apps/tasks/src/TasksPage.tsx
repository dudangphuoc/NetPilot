import { TaskList } from "./TaskList";
import { TaskDetail } from "./TaskDetail";
import { JiraToolbar } from "./JiraImport";
import { cx } from "@copilot/ui";

export function TasksPage({ itemId }: { itemId?: string }) {
  return (
    <div className="flex min-h-0 flex-1">
      <section className={cx("min-h-0 overflow-y-auto", itemId ? "hidden shrink-0 border-r border-line lg:block lg:w-80 xl:w-96" : "w-full min-w-0 flex-1")}>
        <JiraToolbar />
        <TaskList activeId={itemId} compact={!!itemId} />
      </section>
      {itemId && (
        <section className="flex min-h-0 min-w-0 flex-1">
          <TaskDetail key={itemId} itemId={itemId} />
        </section>
      )}
    </div>
  );
}
