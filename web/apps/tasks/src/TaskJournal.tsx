import { useState } from "react";
import { Card, cx, t } from "@copilot/ui";
import { TaskComments } from "./TaskComments";
import { TaskWorklogs } from "./TaskWorklogs";

export function TaskJournal({ itemId }: { itemId: string }) {
  const [tab, setTab] = useState<"comments" | "worklogs">("comments");
  const tabButton = (key: typeof tab, label: string) => (
    <button type="button" className={cx("rounded px-2 py-0.5 text-xs", tab === key ? "bg-surface-2 text-fg" : "text-fg-muted")} onClick={() => setTab(key)}>{label}</button>
  );
  return (
    <Card className="mt-4" title={<span className="flex gap-1">{tabButton("comments", t("Bình luận"))}{tabButton("worklogs", t("Worklog"))}</span>}>
      {tab === "comments" ? <TaskComments itemId={itemId} /> : <TaskWorklogs itemId={itemId} />}
    </Card>
  );
}
