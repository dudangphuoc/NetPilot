import { useState } from "react";
import { Link } from "@tanstack/react-router";
import { MoreHorizontal } from "lucide-react";
import type { TaskItem, TaskSprint } from "@copilot/client";
import { cx, t } from "@copilot/ui";
import { CATEGORIES, categoryLabel } from "./taskData";
import { categoryPatch, sprintPatch, type ItemPatch } from "./SprintData";

type Props = { item: TaskItem; active: boolean; assignee: string; sprints: TaskSprint[]; canWrite: boolean; onPatch: (item: TaskItem, patch: ItemPatch) => void };

export function BoardCard({ item, active, assignee, sprints, canWrite, onPatch }: Props) {
  const [menu, setMenu] = useState(false);
  return (
    <div draggable={canWrite} onDragStart={(e) => { e.dataTransfer.setData("text/plain", item.id); e.dataTransfer.effectAllowed = "move"; }}
      className={cx("relative rounded-md border border-line bg-surface px-2 py-1.5 text-sm hover:bg-surface-2", active && "border-primary bg-surface-2", canWrite && "cursor-grab")}>
      <Link to="/i/$itemId" params={{ itemId: item.id }} className="block pr-6">
        <div className="flex items-center gap-2">
          <span className="mono shrink-0 text-xs text-fg-muted">{item.key}</span>
          <span className="min-w-0 flex-1 truncate">{item.title}</span>
        </div>
        <div className="mt-0.5 flex gap-2 text-xs text-fg-subtle">
          <span>{item.status || "—"}</span>
          {item.priority && <span>{item.priority}</span>}
          {assignee && <span className="truncate">{assignee}</span>}
          {item.deletedRemoteAt && <span className="text-danger">{t("Đã xoá ở nguồn")}</span>}
        </div>
      </Link>
      {canWrite && <button className="btn-ghost absolute right-1 top-1 px-1 py-0.5" onClick={() => setMenu((m) => !m)} aria-label={t("Thao tác task")} aria-expanded={menu}><MoreHorizontal size={14} /></button>}
      {menu && <CardMenu item={item} sprints={sprints} onPick={(patch) => { setMenu(false); onPatch(item, patch); }} />}
    </div>
  );
}

function CardMenu({ item, sprints, onPick }: { item: TaskItem; sprints: TaskSprint[]; onPick: (patch: ItemPatch) => void }) {
  const open = sprints.filter((s) => s.state !== "closed" && (!s.projectId || s.projectId === item.projectId));
  return (
    <div className="absolute right-1 top-7 z-10 w-56 space-y-2 rounded-md border border-line bg-overlay p-2 text-xs shadow-lg">
      <div>
        <div className="mb-1 font-semibold text-fg-subtle">{t("Chuyển cột")}</div>
        <div className="flex flex-wrap gap-1">
          {CATEGORIES.filter((c) => c !== item.statusCategory).map((c) => (
            <button key={c} className="btn-ghost px-2 py-0.5 text-xs" onClick={() => onPick(categoryPatch(c))}>{categoryLabel(c)}</button>
          ))}
        </div>
      </div>
      <label className="block">
        <span className="mb-1 block font-semibold text-fg-subtle">{t("Sprint")}</span>
        <select className="input w-full text-xs" value={item.sprintId} onChange={(e) => onPick(sprintPatch(e.target.value))}>
          <option value="">{t("Backlog")}</option>
          {item.sprintId && !open.some((s) => s.id === item.sprintId) && <option value={item.sprintId}>{sprints.find((s) => s.id === item.sprintId)?.name ?? "…"}</option>}
          {open.map((s) => <option key={s.id} value={s.id}>{s.name}</option>)}
        </select>
      </label>
    </div>
  );
}
