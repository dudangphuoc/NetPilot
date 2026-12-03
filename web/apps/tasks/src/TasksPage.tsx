import { TaskList } from "./TaskList";
import { TaskDetail } from "./TaskDetail";
import { JiraToolbar } from "./JiraImport";
import { cx, t } from "@copilot/ui";

export function TasksPage({ itemId }: { itemId?: string }) {
  return (
    <div className="flex min-h-0 flex-1">
      <section className={cx("min-h-0 w-full shrink-0 overflow-y-auto border-r border-line lg:w-96", itemId && "hidden lg:block")}>
        <JiraToolbar />
        <TaskList activeId={itemId} />
      </section>
      <section className={cx("flex min-h-0 min-w-0 flex-1", !itemId && "hidden lg:flex")}>
        {itemId ? <TaskDetail key={itemId} itemId={itemId} /> : <div className="grid flex-1 place-items-center text-sm text-fg-subtle">{t("Chọn một task để xem chi tiết.")}</div>}
      </section>
    </div>
  );
}
