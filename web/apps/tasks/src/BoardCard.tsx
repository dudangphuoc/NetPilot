import { Link } from "@tanstack/react-router";
import type { TaskItem } from "@copilot/client";
import { cx, t } from "@copilot/ui";

type Props = { item: TaskItem; projectId: string; active: boolean; assignee: string; canWrite: boolean; extra?: string[] };

export function BoardCard({ item, projectId, active, assignee, canWrite, extra = [] }: Props) {
  const sub = item.subIssues && item.subIssues.total > 0 ? `${item.subIssues.done}/${item.subIssues.total}` : "";
  return (
    <div draggable={canWrite} onDragStart={(e) => { e.dataTransfer.setData("text/plain", item.id); e.dataTransfer.effectAllowed = "move"; }}
      className={cx("rounded-md border border-line bg-surface px-2 py-1.5 text-sm hover:bg-surface-2", active && "border-primary bg-surface-2", canWrite && "cursor-grab")}>
      <Link to="/p/$projectId/i/$itemId" params={{ projectId, itemId: item.id }} search={true} className="block">
        <div className="mono text-xs text-fg-muted">{item.key}</div>
        <div className="line-clamp-2">{item.title}</div>
        <div className="mt-1 flex flex-wrap gap-x-2 gap-y-0.5 text-xs text-fg-subtle">
          {item.status && <span>{item.status}</span>}
          {assignee && <span className="truncate">{assignee}</span>}
          {sub && <span title={t("Sub-issue xong")}>☑ {sub}</span>}
          {item.labels.map((l) => <span key={l} className="rounded bg-surface-2 px-1">{l}</span>)}
          {extra.filter(Boolean).map((x, i) => <span key={i}>{x}</span>)}
          {item.deletedRemoteAt && <span className="text-danger">{t("Đã xoá ở nguồn")}</span>}
        </div>
      </Link>
    </div>
  );
}
