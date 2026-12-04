import { Link } from "@tanstack/react-router";
import { useMutation, useQuery } from "@tanstack/react-query";
import { api, errorMessage, type ProjectField, type TaskItem } from "@copilot/client";
import { Card, cx, ErrorBox, t, useWorkspaceId } from "@copilot/ui";
import { EDITABLE_KINDS, useFields, useInvalidateItems, usePeople, useSetFieldValue } from "./taskData";
import { useSprints } from "./SprintData";
import { ViewFieldCell } from "./ViewFieldCell";
import { CONTROL, PROPERTY_GRID, PropertyRow, VALUE_TEXT } from "./task/PropertyRow";

const SHOWN = new Set<string>([...EDITABLE_KINDS, "sub_issues_progress"]);

export function TaskFieldRows({ item, projectId, canWrite, skip }: { item: TaskItem; projectId: string; canWrite: boolean; skip: (f: ProjectField) => boolean }) {
  const { fields } = useFields(projectId);
  const { sprints } = useSprints(projectId);
  const { name } = usePeople();
  return <>{fields.filter((f) => SHOWN.has(f.kind) && !skip(f)).map((f) => (
    <FieldRow key={f.id} item={item} field={f} projectId={projectId} canWrite={canWrite} sprints={sprints} name={name} />
  ))}</>;
}

function FieldRow({ item, field, projectId, canWrite, sprints, name }: {
  item: TaskItem; field: ProjectField; projectId: string; canWrite: boolean; sprints: ReturnType<typeof useSprints>["sprints"]; name: (id: string) => string;
}) {
  const set = useSetFieldValue(projectId);
  return (
    <PropertyRow label={field.name} error={set.error ? errorMessage(set.error) : null}>
      <div className="flex h-8 w-full items-center">
        <ViewFieldCell item={item} field={field} sprints={sprints} canWrite={canWrite && !set.isPending} name={name} control={CONTROL}
          onSet={(value) => set.mutate({ itemId: item.id, fieldId: field.id, value })} />
      </div>
    </PropertyRow>
  );
}

function useProjectTasks(projectId: string) {
  const ws = useWorkspaceId();
  const query = useQuery({
    queryKey: ["task-items", ws, "project-all", projectId],
    queryFn: () => api.tasks.listTaskItems({ workspaceId: ws, projectId, limit: 200 }),
    enabled: !!ws,
  });
  return query.data?.items ?? [];
}

function useSetParent(projectId: string) {
  const invalidate = useInvalidateItems();
  return useMutation({
    mutationFn: ({ child, parentId }: { child: string; parentId: string; previous: string }) => api.tasks.setItemParent({ projectId, itemId: child, parentId }),
    onSuccess: (_r, v) => { invalidate(v.child); if (v.parentId) invalidate(v.parentId); if (v.previous) invalidate(v.previous); },
  });
}

export function ParentRow({ item, projectId, canWrite }: { item: TaskItem; projectId: string; canWrite: boolean }) {
  const all = useProjectTasks(projectId);
  const parent = useSetParent(projectId);
  const up = all.find((i) => i.id === item.parentId);
  const candidates = all.filter((i) => i.id !== item.id && i.parentId !== item.id && i.id !== item.parentId);
  return (
    <PropertyRow label={t("Task cha")} error={parent.error ? errorMessage(parent.error) : null}>
      <select className={CONTROL} value={item.parentId} disabled={!canWrite || parent.isPending} aria-label={t("Task cha")}
        onChange={(e) => parent.mutate({ child: item.id, parentId: e.target.value, previous: item.parentId })}>
        <option value="">—</option>
        {item.parentId && !up && <option value={item.parentId}>…</option>}
        {[...(up ? [up] : []), ...candidates].map((c) => <option key={c.id} value={c.id}>{c.key} · {c.title}</option>)}
      </select>
    </PropertyRow>
  );
}

export function SubIssues({ item, projectId, canWrite }: { item: TaskItem; projectId: string; canWrite: boolean }) {
  const all = useProjectTasks(projectId);
  const parent = useSetParent(projectId);
  const children = all.filter((i) => i.parentId === item.id);
  const free = all.filter((i) => !i.parentId && i.id !== item.id && i.id !== item.parentId);
  if (children.length === 0 && !canWrite) return null;
  const done = children.filter((c) => c.statusCategory === "done").length;
  return (
    <Card title={t("Sub-issue")}>
      <ErrorBox error={parent.error ? errorMessage(parent.error) : null} />
      <div data-pc="props" className={PROPERTY_GRID}>
        <PropertyRow label={t("Tiến độ")}>
          <div data-pc="text" className={cx(VALUE_TEXT, "gap-2")}>
            <span>{done}/{children.length}</span>
            {children.length > 0 && <span className="h-1.5 flex-1 overflow-hidden rounded-full bg-surface-2"><span className="block h-full bg-primary" style={{ width: `${(done / children.length) * 100}%` }} /></span>}
          </div>
        </PropertyRow>
      </div>
      {children.length > 0 && (
        <ul className="mb-2 space-y-1 text-sm">
          {children.map((c) => (
            <li key={c.id} className="flex h-7 items-center gap-2">
              <Link to="/p/$projectId/i/$itemId" params={{ projectId, itemId: c.id }} className="min-w-0 flex-1 truncate hover:underline">
                <span className="mono mr-1 text-xs text-fg-muted">{c.key}</span>{c.title}
              </Link>
              <span className="shrink-0 text-xs text-fg-subtle">{c.status}</span>
              {canWrite && <button type="button" className="btn-ghost h-6 px-1.5 text-xs" disabled={parent.isPending} onClick={() => parent.mutate({ child: c.id, parentId: "", previous: item.id })}>{t("Gỡ")}</button>}
            </li>
          ))}
        </ul>
      )}
      {canWrite && (
        <select className={CONTROL} value="" aria-label={t("Thêm task có sẵn làm sub-issue")}
          onChange={(e) => { if (e.target.value) parent.mutate({ child: e.target.value, parentId: item.id, previous: "" }); }}>
          <option value="">{t("Thêm task có sẵn…")}</option>
          {free.map((c) => <option key={c.id} value={c.id}>{c.key} · {c.title}</option>)}
        </select>
      )}
    </Card>
  );
}
