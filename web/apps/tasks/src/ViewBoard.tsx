import type { ProjectField, ProjectItemGroup, ProjectView, TaskItem } from "@copilot/client";
import { t } from "@copilot/ui";
import { BoardColumn } from "./BoardColumn";
import { BoardCard } from "./BoardCard";
import type { FieldInput } from "./taskData";
import type { ItemPatch } from "./SprintData";

type Props = {
  projectId: string; view: ProjectView; groups: ProjectItemGroup[]; fields: ProjectField[]; activeId?: string; canWrite: boolean;
  name: (id: string) => string; onSet: (item: TaskItem, fieldId: string, value: FieldInput) => void; onPatch: (item: TaskItem, patch: ItemPatch) => void;
  showProject?: boolean; canWriteItem?: (item: TaskItem) => boolean;
};

export function ViewBoard({ projectId, view, groups, fields, activeId, canWrite, name, onSet, onPatch, showProject, canWriteItem }: Props) {
  const column = view.config?.columnField || fields.find((f) => f.kind === "status")?.id || "";
  const all = groups.flatMap((g) => g.items.map((v) => v.item!)).filter(Boolean);
  const shown = (view.config?.visibleFields ?? []).map((id) => fields.find((f) => f.id === id)).filter((f): f is ProjectField => !!f && f.kind === "number");
  const drop = (key: string, itemId: string) => {
    const item = all.find((i) => i.id === itemId);
    if (!item || canWriteItem?.(item) === false) return;
    if (column === "assignee") {
      if (item.assigneePersonId !== key) onPatch(item, key ? { assigneePersonId: key } : { clearFields: ["assignee_person_id"] });
      return;
    }
    onSet(item, column, { optionId: key });
  };
  return (
    <div className="flex min-h-0 flex-1 gap-3 overflow-x-auto pb-2">
      {groups.map((g) => (
        <BoardColumn key={g.key} title={g.name || t("Không có giá trị")} color={g.color} count={g.items.length} canDrop={canWrite} onDrop={(id) => drop(g.key, id)}>
          {g.items.map(({ item }) => item && (
            <BoardCard key={item.id} item={item} projectId={showProject ? item.projectId : projectId} active={item.id === activeId} assignee={name(item.assigneePersonId)}
              canWrite={canWrite && (canWriteItem?.(item) ?? true)}
              extra={shown.map((f) => { const v = item.fieldValues.find((x) => x.fieldId === f.id)?.numberValue; return v !== undefined ? `${f.name}: ${v}` : ""; })} />
          ))}
        </BoardColumn>
      ))}
      {groups.length === 0 && <div className="p-4 text-sm text-fg-subtle">{t("Chưa có task nào khớp view này.")}</div>}
    </div>
  );
}
