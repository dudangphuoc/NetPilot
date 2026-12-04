import { useState, type CSSProperties } from "react";
import { TaskList } from "./TaskList";
import { TaskDetail } from "./TaskDetail";
import { cx, t } from "@copilot/ui";
import { detailWidth, detailWidthKey, readNumber, startResize, writeNumber } from "./layoutStore";

export function TasksPage({ itemId, viewId }: { itemId?: string; viewId?: string }) {
  const [width, setWidth] = useState(() => readNumber(detailWidthKey, detailWidth.def, detailWidth.min, detailWidth.max));
  const reset = () => { setWidth(detailWidth.def); writeNumber(detailWidthKey, detailWidth.def); };
  const style = { "--detail-w": `${width}px` } as CSSProperties;
  return (
    <div className="flex min-h-0 flex-1">
      <section className={cx("min-h-0 min-w-0 flex-1 flex-col overflow-hidden", itemId ? "hidden xl:flex" : "flex")}>
        <TaskList viewId={viewId} activeId={itemId} />
      </section>
      {itemId && (
        <section style={style} className="relative flex min-h-0 w-full min-w-0 border-l border-line xl:w-[var(--detail-w)] xl:shrink-0">
          <div
            className="absolute inset-y-0 -left-0.5 z-10 hidden w-1 cursor-col-resize hover:bg-accent/40 xl:block"
            title={t("Kéo để đổi độ rộng")}
            onPointerDown={(e) => startResize(e, width, -1, detailWidth.min, detailWidth.max, setWidth, (w) => writeNumber(detailWidthKey, w))}
            onDoubleClick={reset}
          />
          <TaskDetail key={itemId} itemId={itemId} />
        </section>
      )}
    </div>
  );
}
