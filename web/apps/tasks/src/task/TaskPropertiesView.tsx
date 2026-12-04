import { timestampDate } from "@bufbuild/protobuf/wkt";
import type { ProjectField, TaskItem, TaskSprint } from "@copilot/client";
import { Card, t } from "@copilot/ui";
import { iterationField, sprintStateLabel, useSprints } from "../SprintData";
import { fieldValue, useFields, usePeople } from "../taskData";
import { PROPERTY_GRID, PropertyRow, VALUE_TEXT } from "./PropertyRow";
import { TimeRow } from "./TimeRow";

const SHOWN = new Set<string>(["number", "date", "text", "single_select"]);

function Value({ text }: { text?: string }) {
  return <div data-pc="text" className={VALUE_TEXT}>{text || <span className="text-fg-subtle">—</span>}</div>;
}

function hours(item: TaskItem): string {
  return item.estimateSeconds !== undefined ? String(Math.round((item.estimateSeconds / 3600) * 100) / 100) : "";
}

function customValue(item: TaskItem, field: ProjectField): string {
  const v = fieldValue(item, field.id);
  if (!v) return "";
  if (field.kind === "single_select") return field.options.find((o) => o.id === v.optionId)?.name ?? "";
  if (field.kind === "number") return v.numberValue !== undefined ? String(v.numberValue) : "";
  return field.kind === "date" ? v.dateValue ?? "" : v.textValue ?? "";
}

function sprintText(sprints: TaskSprint[], item: TaskItem): string {
  const s = sprints.find((x) => x.id === item.sprintId);
  return s ? `${s.name} · ${sprintStateLabel(s.state)}` : t("Backlog");
}

export function TaskPropertiesView({ item, projectId, skip, bare }: { item: TaskItem; projectId: string; skip: (f: ProjectField) => boolean; bare?: boolean }) {
  const { fields } = useFields(projectId);
  const { sprints } = useSprints(projectId);
  const { name } = usePeople();
  const custom = fields.filter((f) => SHOWN.has(f.kind) && !skip(f));
  const grid = (
      <div data-pc="props" className={PROPERTY_GRID}>
        <PropertyRow label={t("Trạng thái")}><Value text={item.status} /></PropertyRow>
        <PropertyRow label={t("Người làm")}><Value text={item.assigneePersonId ? name(item.assigneePersonId) : ""} /></PropertyRow>
        <PropertyRow label={iterationField(fields)?.name ?? t("Iteration")}><Value text={sprintText(sprints, item)} /></PropertyRow>
        <PropertyRow label={t("Độ ưu tiên")}><Value text={item.priority} /></PropertyRow>
        <PropertyRow label={t("Hạn")}><Value text={item.dueAt ? timestampDate(item.dueAt).toISOString().slice(0, 10) : ""} /></PropertyRow>
        <PropertyRow label={t("Ước lượng (giờ)")}><Value text={hours(item)} /></PropertyRow>
        <PropertyRow label={t("Story point")}><Value text={item.storyPoints !== undefined ? String(item.storyPoints) : ""} /></PropertyRow>
        <TimeRow itemId={item.id} canWrite={false} />
        <PropertyRow label={t("Nhãn")}><Value text={item.labels.join(", ")} /></PropertyRow>
        {custom.map((f) => <PropertyRow key={f.id} label={f.name}><Value text={customValue(item, f)} /></PropertyRow>)}
        <PropertyRow label={t("Task cha")}><Value text={item.parentId ? t("Có") : ""} /></PropertyRow>
      </div>
  );
  return bare ? grid : <Card title={t("Thuộc tính")}>{grid}</Card>;
}
