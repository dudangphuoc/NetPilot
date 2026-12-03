import { useState } from "react";
import type { TaskItem, TaskSprint } from "@copilot/client";
import { cx, t } from "@copilot/ui";
import { categoryLabel } from "./taskData";
import { categoryPatch, type ItemPatch } from "./SprintData";
import { BoardCard } from "./BoardCard";

type Props = {
  category: string; items: TaskItem[]; all: TaskItem[]; activeId?: string; sprints: TaskSprint[]; canWrite: boolean;
  name: (id: string) => string; onPatch: (item: TaskItem, patch: ItemPatch) => void;
};

export function BoardColumn({ category, items, all, activeId, sprints, canWrite, name, onPatch }: Props) {
  const [over, setOver] = useState(false);
  const drop = (id: string) => {
    const item = all.find((i) => i.id === id);
    if (item && item.statusCategory !== category) onPatch(item, categoryPatch(category));
  };
  return (
    <div className={cx("flex min-w-0 flex-col rounded-lg bg-surface-2/50 p-2", over && "ring-2 ring-primary")}
      onDragOver={(e) => { if (!canWrite) return; e.preventDefault(); setOver(true); }} onDragLeave={() => setOver(false)}
      onDrop={(e) => { e.preventDefault(); setOver(false); drop(e.dataTransfer.getData("text/plain")); }}>
      <div className="mb-2 flex items-center gap-2 px-1 text-[11px] font-semibold uppercase tracking-wide text-fg-subtle">{categoryLabel(category)}<span>{items.length}</span></div>
      <div className="space-y-1.5">
        {items.map((i) => <BoardCard key={i.id} item={i} active={i.id === activeId} assignee={name(i.assigneePersonId)} sprints={sprints} canWrite={canWrite} onPatch={onPatch} />)}
        {items.length === 0 && <div className="px-1 py-3 text-center text-xs text-fg-subtle">{t("Kéo task vào đây")}</div>}
      </div>
    </div>
  );
}
