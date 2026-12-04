import { useState } from "react";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { ExternalLink, RefreshCw, Send } from "lucide-react";
import { api, errorMessage, type TaskJiraLink } from "@copilot/client";
import { Badge, Card, ErrorBox, InfoTip, RelTime, t, useWorkspaceId } from "@copilot/ui";
import { categoryLabel } from "./taskData";
import { useProjectCan } from "./projectCan";

function tone(category: string) {
  return category === "done" ? "emerald" : category === "in_progress" ? "sky" : "slate";
}

export function TaskJira({ itemId, boardStatus, boardCategory, onChanged }: { itemId: string; boardStatus: string; boardCategory: string; onChanged: () => void }) {
  const ws = useWorkspaceId();
  const can = useProjectCan();
  const queries = useQueryClient();
  const link = useQuery({ queryKey: ["task-jira-link", ws, itemId], queryFn: () => api.tasksJira.getTaskJiraLink({ workspaceId: ws, itemId }), enabled: !!ws });
  const refresh = () => { void queries.invalidateQueries({ queryKey: ["task-jira-link", ws, itemId] }); void queries.invalidateQueries({ queryKey: ["jira-conflicts", ws] }); onChanged(); };
  const pull = useMutation({ mutationFn: () => api.tasksJira.pullJiraStatus({ workspaceId: ws, itemId }), onSuccess: refresh });
  const row = link.data?.link;
  if (link.error) return <ErrorBox error={errorMessage(link.error)} />;
  if (!row) return null;
  const actions = can("tasks.admin") && (
    <button className="btn-ghost px-2 py-1 text-xs" disabled={pull.isPending} onClick={() => pull.mutate()} title={t("Đọc lại issue từ Jira ngay")}>
      <RefreshCw size={12} className={pull.isPending ? "animate-spin" : ""} />{t("Kéo trạng thái Jira")}
    </button>
  );
  return (
    <Card title={t("Jira")} actions={actions}>
      <JiraSummary row={row} boardStatus={boardStatus} boardCategory={boardCategory} />
      <ErrorBox error={pull.error ? errorMessage(pull.error) : null} />
      {pull.data && pull.data.missing > 0 && <p className="mt-2 text-xs text-danger">{t("Jira không trả về issue này (đã xoá hoặc tài khoản dịch vụ không còn quyền xem).")}</p>}
      {can("tasks.write") && <PushStatus itemId={itemId} current={row.jiraStatus} onPushed={refresh} />}
    </Card>
  );
}

function JiraSummary({ row, boardStatus, boardCategory }: { row: TaskJiraLink; boardStatus: string; boardCategory: string }) {
  return (
    <div className="grid gap-3 text-sm">
      <div className="min-w-0">
        <div className="text-xs text-fg-subtle">{t("Issue")}</div>
        <a className="mono inline-flex items-center gap-1 hover:underline" href={row.url} target="_blank" rel="noopener noreferrer">{row.jiraKey}<ExternalLink size={12} /></a>
        <div className="truncate text-xs text-fg-muted">{row.connectionName}</div>
      </div>
      <div className="min-w-0">
        <div className="text-xs text-fg-subtle">{t("Trạng thái Jira (chỉ đọc)")}</div>
        {row.jiraStatus ? <Badge tone={tone(row.jiraStatusCategory)}>{row.jiraStatus}</Badge> : <span className="text-xs text-fg-muted">{t("Chưa đọc — bấm kéo trạng thái")}</span>}
        {row.jiraStatusCategory && <span className="ml-2 text-xs text-fg-muted">{categoryLabel(row.jiraStatusCategory)}</span>}
        {row.jiraStatusAt && <div className="text-xs text-fg-subtle">{t("Đổi trên Jira")} <RelTime at={row.jiraStatusAt} /></div>}
      </div>
      <div className="min-w-0">
        <div className="flex items-center gap-1 text-xs text-fg-subtle">{t("Trạng thái board")}<InfoTip label={t("Hướng dẫn")} align="right">{t("Jira không đổi trạng thái board và ngược lại.")}</InfoTip></div>
        <Badge tone={tone(boardCategory)}>{boardStatus}</Badge>
      </div>
      <div className="min-w-0">
        <div className="text-xs text-fg-subtle">{t("Đọc từ Jira lần cuối")}</div>
        <div className="text-xs"><RelTime at={row.syncedAt} /></div>
      </div>
    </div>
  );
}

function PushStatus({ itemId, current, onPushed }: { itemId: string; current: string; onPushed: () => void }) {
  const ws = useWorkspaceId();
  const [open, setOpen] = useState(false);
  const [choice, setChoice] = useState("");
  const options = useQuery({ queryKey: ["jira-transitions", ws, itemId, current], queryFn: () => api.tasksJira.listJiraTransitions({ workspaceId: ws, itemId }), enabled: open && !!ws });
  const push = useMutation({
    mutationFn: () => api.tasksJira.pushJiraStatus({ workspaceId: ws, itemId, transitionId: choice }),
    onSuccess: () => { setOpen(false); setChoice(""); onPushed(); },
  });
  if (!open) return <button className="btn-ghost mt-3 text-xs" onClick={() => setOpen(true)}><Send size={12} />{t("Đẩy trạng thái lên Jira")}</button>;
  const list = options.data?.transitions ?? [];
  return (
    <div className="mt-3 rounded-md border border-line p-3">
      <ErrorBox error={options.error ? errorMessage(options.error) : push.error ? errorMessage(push.error) : null} />
      <div className="flex flex-wrap items-center gap-2">
        <select className="input max-w-xs" value={choice} onChange={(e) => setChoice(e.target.value)} disabled={options.isLoading} aria-label={t("Bước chuyển Jira")}>
          <option value="">{options.isLoading ? t("Đang tải…") : list.length === 0 ? t("Jira không có bước chuyển nào") : t("Chọn bước chuyển")}</option>
          {list.map((o) => <option key={o.id} value={o.id}>{o.name} → {o.toStatus}</option>)}
        </select>
        <button className="btn-primary" disabled={!choice || push.isPending} onClick={() => push.mutate()}>{t("Đẩy lên Jira")}</button>
        <InfoTip label={t("Hướng dẫn")} align="right">{t("Chọn bước chuyển Jira cho phép từ trạng thái hiện tại. Trạng thái board giữ nguyên.")}</InfoTip>
        <button className="btn-ghost" onClick={() => { setOpen(false); setChoice(""); push.reset(); }}>{t("Huỷ")}</button>
      </div>
    </div>
  );
}
