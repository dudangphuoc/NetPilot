import type { TaskItem } from "@copilot/client";
import { t } from "@copilot/ui";
import { iterationField, useSprints } from "../SprintData";
import { useFields, usePeople } from "../taskData";

function Chip({ label, value, onClick }: { label: string; value: string; onClick: () => void }) {
  return (
    <button type="button" data-pc="chip" className="badge h-6 max-w-60 bg-surface-2 text-fg hover:bg-line" onClick={onClick} title={`${label}: ${value}`}>
      <span className="text-fg-muted">{label}</span>
      <span className="truncate">{value}</span>
    </button>
  );
}

export function TaskChips({ item, projectId, onOpen }: { item: TaskItem; projectId: string; onOpen: () => void }) {
  const { fields } = useFields(projectId);
  const { sprints } = useSprints(projectId);
  const { name } = usePeople();
  const sprint = sprints.find((s) => s.id === item.sprintId);
  return (
    <div data-pc="chips" className="flex flex-wrap items-center gap-1.5">
      <Chip label={t("Trạng thái")} value={item.status || "—"} onClick={onOpen} />
      <Chip label={t("Người làm")} value={item.assigneePersonId ? name(item.assigneePersonId) : "—"} onClick={onOpen} />
      <Chip label={iterationField(fields)?.name ?? t("Iteration")} value={sprint?.name ?? t("Backlog")} onClick={onOpen} />
      <Chip label={t("Độ ưu tiên")} value={item.priority || "—"} onClick={onOpen} />
    </div>
  );
}
