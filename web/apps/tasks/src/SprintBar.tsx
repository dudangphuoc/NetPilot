import { useState } from "react";
import { Plus } from "lucide-react";
import type { ProjectField, TaskSprint } from "@copilot/client";
import { cx, t } from "@copilot/ui";
import { sprintRange, sprintStateLabel } from "./SprintData";
import { SprintSheet } from "./SprintSheet";
import { useProjectCan } from "./projectCan";

export function SprintBar({ projectId, field, iterations }: { projectId: string; field: ProjectField; iterations: TaskSprint[] }) {
  const can = useProjectCan();
  const write = can("tasks.write");
  const [editing, setEditing] = useState<TaskSprint | "new" | null>(null);
  const open = iterations.filter((s) => s.state !== "closed").sort((a, b) => a.startsOn.localeCompare(b.startsOn));
  return (
    <div className="mb-3 flex flex-wrap items-center gap-1.5 text-xs">
      <span className="font-semibold text-fg-subtle">{field.name}</span>
      {open.map((s) => (
        <button key={s.id} disabled={!write} onClick={() => setEditing(s)} title={`${sprintRange(s)} · ${sprintStateLabel(s.state)}`}
          className={cx("rounded-full border px-2 py-0.5", s.state === "active" ? "border-primary text-fg" : "border-line text-fg-muted", write && "hover:bg-surface-2")}>
          {s.name} <span className="text-fg-subtle">{s.startsOn.slice(5)}–{s.endsOn.slice(5)}</span>
        </button>
      ))}
      {open.length === 0 && <span className="text-fg-subtle">{t("Chưa có iteration đang mở")}</span>}
      {write && <button className="btn-ghost px-1.5 py-0.5 text-xs" onClick={() => setEditing("new")}><Plus size={12} />{t("Thêm iteration")}</button>}
      {editing && <SprintSheet sprint={editing === "new" ? undefined : editing} projectId={projectId} fieldId={field.id} onClose={() => setEditing(null)} />}
    </div>
  );
}
