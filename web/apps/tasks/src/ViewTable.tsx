import { Fragment } from "react";
import { Link } from "@tanstack/react-router";
import type { ProjectField, ProjectItemGroup, ProjectView, TaskItem, TaskSprint } from "@copilot/client";
import { cx, Empty, t } from "@copilot/ui";
import { ViewFieldCell } from "./ViewFieldCell";
import type { FieldInput } from "./taskData";

type Props = {
  projectId: string; view: ProjectView; groups: ProjectItemGroup[]; fields: ProjectField[]; sprints: TaskSprint[]; activeId?: string; canWrite: boolean;
  name: (id: string) => string; onSet: (item: TaskItem, fieldId: string, value: FieldInput) => void;
  showProject?: boolean; canWriteItem?: (item: TaskItem) => boolean;
  selected?: ReadonlySet<string>; onSelect?: (ids: string[], on: boolean) => void;
};

export function tableColumns(view: ProjectView, fields: ProjectField[]): ProjectField[] {
  const chosen = view.config?.visibleFields ?? [];
  if (chosen.length) return chosen.map((id) => fields.find((f) => f.id === id)).filter((f): f is ProjectField => !!f && f.name !== "Title");
  return fields.filter((f) => f.kind !== "builtin" || f.name === "Assignees" || f.name === "Labels");
}

export function ViewTable({ projectId, view, groups, fields, sprints, activeId, canWrite, name, onSet, showProject, canWriteItem, selected, onSelect }: Props) {
  const columns = tableColumns(view, fields);
  const lead = (showProject ? 3 : 2) + (onSelect ? 1 : 0);
  const ids = groups.flatMap((g) => g.items.flatMap(({ item }) => (item ? [item.id] : [])));
  const all = ids.length > 0 && ids.every((id) => selected?.has(id));
  const grouped = groups.length > 1 || groups.some((g) => g.key);
  return (
    <div className="min-h-0 flex-1 overflow-auto rounded-md border border-line">
      <table className="w-full min-w-max border-collapse text-sm">
        <thead className="sticky top-0 z-10 bg-surface">
          <tr className="border-b border-line text-left text-xs text-fg-subtle">
            {onSelect && <th className="w-8 px-2 py-1.5"><input type="checkbox" aria-label={t("Chọn tất cả")} checked={all} onChange={() => onSelect(ids, !all)} /></th>}
            <th className="w-10 px-2 py-1.5 font-medium">#</th>
            {showProject && <th className="px-2 py-1.5 font-medium">{t("Project")}</th>}
            <th className="min-w-72 px-2 py-1.5 font-medium">{t("Tiêu đề")}</th>
            {columns.map((f) => <th key={f.id} className="min-w-36 px-2 py-1.5 font-medium">{f.name}</th>)}
          </tr>
        </thead>
        <tbody>
          {groups.map((g) => (
            <Fragment key={g.key}>
              {grouped && <tr className="border-b border-line bg-surface-2/60"><td colSpan={columns.length + lead} className="px-2 py-1 text-xs font-semibold">
                <span className="mr-1 inline-block h-2 w-2 rounded-full" style={g.color ? { background: g.color } : undefined} />{g.name || t("Không có giá trị")} <span className="font-normal text-fg-subtle">{g.items.length}</span>
              </td></tr>}
              {g.items.map(({ item }, i) => item && (
                <tr key={item.id} className={cx("border-b border-line hover:bg-surface-2/40", item.id === activeId && "bg-surface-2")}>
                  {onSelect && <td className="px-2 py-1"><input type="checkbox" aria-label={t("Chọn {key}", { key: item.key })} checked={!!selected?.has(item.id)}
                    onChange={(e) => onSelect([item.id], e.target.checked)} /></td>}
                  <td className="px-2 py-1 text-xs text-fg-subtle">{i + 1}</td>
                  {showProject && <td className="mono px-2 py-1 text-xs text-fg-muted">{item.key.split("-")[0]}</td>}
                  <td className="px-2 py-1"><Link to="/p/$projectId/i/$itemId" params={{ projectId: showProject ? item.projectId : projectId, itemId: item.id }} search={true} className="hover:underline">
                    <span className="mono mr-2 text-xs text-fg-muted">{item.key}</span>{item.title}</Link></td>
                  {columns.map((f) => <td key={f.id} className="px-2 py-1">
                    <ViewFieldCell item={item} field={f} sprints={sprints} canWrite={canWrite && (canWriteItem?.(item) ?? true)} name={name} onSet={(v) => onSet(item, f.id, v)} className="border-transparent bg-transparent hover:border-line" />
                  </td>)}
                </tr>
              ))}
            </Fragment>
          ))}
        </tbody>
      </table>
      {groups.every((g) => g.items.length === 0) && <Empty>{t("Chưa có task nào khớp view này.")}</Empty>}
    </div>
  );
}
