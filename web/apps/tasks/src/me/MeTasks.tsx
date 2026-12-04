import { useState } from "react";
import { useQuery } from "@tanstack/react-query";
import { Link } from "@tanstack/react-router";
import { timestampDate } from "@bufbuild/protobuf/wkt";
import { api, errorMessage, type PortfolioItem } from "@copilot/client";
import { Badge, Card, Empty, ErrorBox, locale, RelTime, Skeleton, t } from "@copilot/ui";
import { Segmented } from "../overview/Segmented";

type Grouping = "due" | "status";

const dueGroups = ["overdue", "today", "week", "later", "none"] as const;

const dueLabels: Record<(typeof dueGroups)[number], string> = {
  overdue: "Quá hạn", today: "Hôm nay", week: "7 ngày tới", later: "Sau đó", none: "Không có hạn",
};

const categoryLabels: Record<string, string> = { todo: "Cần làm", in_progress: "Đang làm", done: "Xong" };

function dueGroup(item: PortfolioItem, now: Date): (typeof dueGroups)[number] {
  if (!item.dueAt) return "none";
  const due = timestampDate(item.dueAt);
  const start = new Date(now.getFullYear(), now.getMonth(), now.getDate());
  const end = new Date(start.getTime() + 86_400_000);
  if (due < start) return "overdue";
  if (due < end) return "today";
  if (due < new Date(start.getTime() + 8 * 86_400_000)) return "week";
  return "later";
}

export function MeTasks() {
  const [grouping, setGrouping] = useState<Grouping>("due");
  const [showDone, setShowDone] = useState(false);
  const list = useQuery({ queryKey: ["portfolio-items", "me"], queryFn: () => api.tasksPortfolio.listPortfolioItems({ assignee: "me" }) });
  const all = list.data?.items ?? [];
  const items = showDone ? all : all.filter((i) => i.statusCategory !== "done");
  const now = new Date();
  const groups = grouping === "due"
    ? dueGroups.map((g) => ({ key: g, name: t(dueLabels[g]), items: items.filter((i) => dueGroup(i, now) === g) }))
    : [...new Set(items.map((i) => i.status))].map((s) => ({ key: s, name: s || t("Không có trạng thái"), items: items.filter((i) => i.status === s) }));
  const sorted = groups.filter((g) => g.items.length > 0).map((g) => ({
    ...g,
    items: [...g.items].sort((a, b) => (a.dueAt ? Number(a.dueAt.seconds) : Infinity) - (b.dueAt ? Number(b.dueAt.seconds) : Infinity)),
  }));
  return <>
    <div className="filter-row mb-3">
      <Segmented label={t("Nhóm theo")} value={grouping} onChange={setGrouping}
        options={[{ key: "due", label: t("Theo hạn") }, { key: "status", label: t("Theo trạng thái") }]} />
      <label className="flex items-center gap-2 text-sm">
        <input type="checkbox" checked={showDone} onChange={(e) => setShowDone(e.target.checked)} />{t("Hiện việc đã xong")}
      </label>
    </div>
    <ErrorBox error={list.error ? errorMessage(list.error) : null} />
    {list.isLoading ? <Skeleton rows={4} /> : sorted.length === 0 ? <Empty>{t("Không có task nào giao cho bạn.")}</Empty> : (
      <div className="flex flex-col gap-3">
        {sorted.map((g) => (
          <Card key={g.key} title={<span>{g.name} <span className="text-fg-subtle">· {g.items.length}</span></span>}>
            <div className="divide-y divide-line">
              {g.items.map((i) => (
                <Link key={i.id} to="/p/$projectId/i/$itemId" params={{ projectId: i.projectId, itemId: i.id }}
                  className="flex flex-wrap items-center gap-2 py-2 text-sm hover:bg-surface-2">
                  <span className="mono text-xs text-fg-subtle">{i.key}</span>
                  <span className="min-w-0 flex-1 truncate">{i.title}</span>
                  {i.health && <Badge tone={/late|risk/i.test(i.health) ? "rose" : "slate"}>{i.health}</Badge>}
                  <Badge tone={i.statusCategory === "done" ? "emerald" : i.statusCategory === "in_progress" ? "sky" : "slate"}>
                    {i.status || t(categoryLabels[i.statusCategory] ?? i.statusCategory)}
                  </Badge>
                  <span className="w-24 text-right text-xs text-fg-subtle">
                    {i.dueAt ? timestampDate(i.dueAt).toLocaleDateString(locale()) : <RelTime at={i.updatedAt} />}
                  </span>
                </Link>
              ))}
            </div>
          </Card>
        ))}
      </div>
    )}
  </>;
}
