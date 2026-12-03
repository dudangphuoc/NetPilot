import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { AlertTriangle } from "lucide-react";
import { api, errorMessage, type JiraConflict } from "@copilot/client";
import { Card, ErrorBox, RelTime, t, useWorkspaceId } from "@copilot/ui";
import { usePeople } from "./taskData";
import { useProjectCan } from "./projectCan";

function fieldLabel(field: string): string {
  switch (field) {
    case "title": return t("Tiêu đề");
    case "description": return t("Mô tả");
    case "assignee": return t("Người nhận");
    case "priority": return t("Độ ưu tiên");
    case "due": return t("Hạn");
    case "estimate": return t("Ước lượng");
    case "story_points": return t("Story point");
    case "labels": return t("Nhãn");
    default: return field;
  }
}

export function TaskConflicts({ itemId, onResolved }: { itemId: string; onResolved: () => void }) {
  const ws = useWorkspaceId();
  const conflicts = useQuery({
    queryKey: ["jira-conflicts", ws, itemId],
    queryFn: () => api.tasksJira.listJiraConflicts({ workspaceId: ws, itemId }),
    enabled: !!ws && !!itemId,
  });
  const mine = conflicts.data?.conflicts ?? [];
  if (conflicts.error) return <ErrorBox error={errorMessage(conflicts.error)} />;
  if (mine.length === 0) return null;
  return (
    <Card className="mb-4" title={<span className="inline-flex items-center gap-1"><AlertTriangle size={14} className="text-danger" />{t("Xung đột với Jira ({n})", { n: mine.length })}</span>}>
      <p className="mb-2 text-xs text-fg-muted">{t("Cả Copilot và Jira cùng sửa các trường này. Chọn giá trị bên nào được giữ cho cả hai phía.")}</p>
      <div className="space-y-3">{mine.map((c) => <Conflict key={c.field} conflict={c} onResolved={onResolved} />)}</div>
    </Card>
  );
}

function Conflict({ conflict, onResolved }: { conflict: JiraConflict; onResolved: () => void }) {
  const ws = useWorkspaceId();
  const can = useProjectCan();
  const queries = useQueryClient();
  const { people } = usePeople();
  const show = (value: string) => {
    if (!value) return t("(trống)");
    if (conflict.field !== "assignee") return value;
    return people.find((p) => p.jiraAccountId === value)?.displayName ?? value;
  };
  const resolve = useMutation({
    mutationFn: (keep: "jira" | "copilot") => api.tasksJira.resolveJiraConflict({ workspaceId: ws, itemId: conflict.itemId, field: conflict.field, keep }),
    onSuccess: () => { void queries.invalidateQueries({ queryKey: ["jira-conflicts", ws] }); onResolved(); },
  });
  return (
    <div className="rounded-md border border-line p-3 text-sm">
      <div className="mb-2 flex flex-wrap items-center gap-2">
        <span className="font-medium">{fieldLabel(conflict.field)}</span>
        <span className="mono text-xs text-fg-muted">{conflict.jiraKey}</span>
        <span className="text-xs text-fg-subtle"><RelTime at={conflict.at} /></span>
      </div>
      <div className="grid gap-2 md:grid-cols-3">
        <Side title={t("Giá trị chung trước đó")} value={show(conflict.base)} />
        <Side title={t("Copilot")} value={show(conflict.local)} />
        <Side title={t("Jira")} value={show(conflict.remote)} />
      </div>
      <ErrorBox error={resolve.error ? errorMessage(resolve.error) : null} />
      {can("tasks.write") && (
        <div className="mt-2 flex flex-wrap gap-2">
          <button className="btn-ghost" disabled={resolve.isPending} onClick={() => resolve.mutate("copilot")}>{t("Giữ giá trị Copilot")}</button>
          <button className="btn-ghost" disabled={resolve.isPending} onClick={() => resolve.mutate("jira")}>{t("Giữ giá trị Jira")}</button>
        </div>
      )}
    </div>
  );
}

function Side({ title, value }: { title: string; value: string }) {
  return (
    <div className="min-w-0">
      <div className="text-xs text-fg-subtle">{title}</div>
      <div className="max-h-40 overflow-y-auto whitespace-pre-wrap break-words rounded bg-surface-2 px-2 py-1 text-xs">{value}</div>
    </div>
  );
}
