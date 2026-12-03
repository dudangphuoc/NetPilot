import { useState } from "react";
import { Link } from "@tanstack/react-router";
import { useMutation, useQuery } from "@tanstack/react-query";
import { api, errorMessage, type TaskItem } from "@copilot/client";
import { Card, ErrorBox, Field, t, useWorkspaceId } from "@copilot/ui";
import { EDITABLE_KINDS, useFields, useInvalidateItems, usePeople, useSetFieldValue } from "./taskData";
import { useSprints } from "./SprintData";
import { ViewFieldCell } from "./ViewFieldCell";
import { useProjectCan } from "./projectCan";

const SHOWN = new Set<string>([...EDITABLE_KINDS, "sub_issues_progress"]);

export function TaskFields({ item, projectId }: { item: TaskItem; projectId: string }) {
  const can = useProjectCan();
  const { fields, error } = useFields(projectId);
  const { sprints } = useSprints(projectId);
  const { name } = usePeople();
  const set = useSetFieldValue(projectId);
  const canWrite = can("tasks.write");
  return (
    <Card title={t("Trường của project")}>
      <ErrorBox error={error ? errorMessage(error) : set.error ? errorMessage(set.error) : null} />
      <div className="grid gap-3 sm:grid-cols-2">
        {fields.filter((f) => SHOWN.has(f.kind)).map((f) => (
          <Field key={f.id} label={f.name}>
            <ViewFieldCell item={item} field={f} sprints={sprints} canWrite={canWrite && !set.isPending} name={name} className="py-1.5 text-sm"
              onSet={(value) => set.mutate({ itemId: item.id, fieldId: f.id, value })} />
          </Field>
        ))}
      </div>
      <SubIssues item={item} projectId={projectId} canWrite={canWrite} />
    </Card>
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

function SubIssues({ item, projectId, canWrite }: { item: TaskItem; projectId: string; canWrite: boolean }) {
  const all = useProjectTasks(projectId);
  const invalidate = useInvalidateItems();
  const parent = useMutation({
    mutationFn: ({ child, parentId }: { child: string; parentId: string }) => api.tasks.setItemParent({ projectId, itemId: child, parentId }),
    onSuccess: (_r, v) => { invalidate(v.child); invalidate(item.id); },
  });
  const children = all.filter((i) => i.parentId === item.id);
  const done = children.filter((c) => c.statusCategory === "done").length;
  const candidates = all.filter((i) => i.id !== item.id && i.parentId !== item.id && i.id !== item.parentId);
  const up = all.find((i) => i.id === item.parentId);
  return (
    <div className="mt-4 space-y-3 border-t border-line pt-3 text-sm">
      <ErrorBox error={parent.error ? errorMessage(parent.error) : null} />
      <Field label={t("Task cha")}>
        <select className="input" value={item.parentId} disabled={!canWrite || parent.isPending} onChange={(e) => parent.mutate({ child: item.id, parentId: e.target.value })}>
          <option value="">—</option>
          {item.parentId && !up && <option value={item.parentId}>…</option>}
          {[...(up ? [up] : []), ...candidates.filter((c) => c.id !== up?.id && c.id !== item.id)].map((c) => <option key={c.id} value={c.id}>{c.key} · {c.title}</option>)}
        </select>
      </Field>
      <div>
        <div className="mb-1 flex items-center gap-2 text-xs font-semibold text-fg-subtle">
          {t("Sub-issue")}<span className="font-normal">{done}/{children.length}</span>
          {children.length > 0 && <span className="h-1.5 w-24 overflow-hidden rounded-full bg-surface-2"><span className="block h-full bg-primary" style={{ width: `${(done / children.length) * 100}%` }} /></span>}
        </div>
        <ul className="space-y-1">
          {children.map((c) => (
            <li key={c.id} className="flex items-center gap-2">
              <Link to="/p/$projectId/i/$itemId" params={{ projectId, itemId: c.id }} className="min-w-0 flex-1 truncate hover:underline">
                <span className="mono mr-1 text-xs text-fg-muted">{c.key}</span>{c.title}
              </Link>
              <span className="text-xs text-fg-subtle">{c.status}</span>
              {canWrite && <button className="btn-ghost px-1.5 py-0.5 text-xs" disabled={parent.isPending} onClick={() => parent.mutate({ child: c.id, parentId: "" })}>{t("Gỡ")}</button>}
            </li>
          ))}
        </ul>
        {canWrite && <AddChild item={item} projectId={projectId} candidates={candidates.filter((c) => !c.parentId)} onLink={(child) => parent.mutate({ child, parentId: item.id })} />}
      </div>
    </div>
  );
}

function AddChild({ item, projectId, candidates, onLink }: { item: TaskItem; projectId: string; candidates: TaskItem[]; onLink: (id: string) => void }) {
  const ws = useWorkspaceId();
  const invalidate = useInvalidateItems();
  const [title, setTitle] = useState("");
  const create = useMutation({
    mutationFn: async () => {
      const r = await api.tasks.createTaskItem({ workspaceId: ws, title: title.trim(), projectId });
      if (r.item) await api.tasks.setItemParent({ projectId, itemId: r.item.id, parentId: item.id });
    },
    onSuccess: () => { setTitle(""); invalidate(item.id); },
  });
  return (
    <div className="mt-2 grid gap-2 sm:grid-cols-2">
      <form className="flex gap-2" onSubmit={(e) => { e.preventDefault(); if (title.trim()) create.mutate(); }}>
        <input className="input flex-1 text-xs" placeholder={t("Sub-issue mới…")} value={title} onChange={(e) => setTitle(e.target.value)} />
        <button className="btn-ghost text-xs" disabled={!title.trim() || create.isPending}>{t("Tạo")}</button>
      </form>
      <select className="input text-xs" value="" onChange={(e) => e.target.value && onLink(e.target.value)} aria-label={t("Thêm task có sẵn làm sub-issue")}>
        <option value="">{t("Thêm task có sẵn…")}</option>
        {candidates.map((c) => <option key={c.id} value={c.id}>{c.key} · {c.title}</option>)}
      </select>
      <div className="sm:col-span-2"><ErrorBox error={create.error ? errorMessage(create.error) : null} /></div>
    </div>
  );
}
