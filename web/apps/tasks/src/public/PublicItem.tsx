import { useQuery } from "@tanstack/react-query";
import { Link } from "@tanstack/react-router";
import { ArrowLeft } from "lucide-react";
import { Badge, Card, Skeleton, t } from "@copilot/ui";
import { Markdown } from "../Markdown";
import { day, publicGet, type PublicItemDetailData } from "./publicApi";
import { PublicError, PublicFrame } from "./PublicFrame";

export function PublicItem({ slug, number }: { slug: string; number: string }) {
  const data = useQuery({ queryKey: ["public", slug, "item", number], queryFn: () => publicGet<PublicItemDetailData>(slug, `/items/${encodeURIComponent(number)}`), retry: false });
  const d = data.data;
  const back = <Link to="/public/$slug" params={{ slug }} className="btn-ghost"><ArrowLeft size={14} />{t("Quay lại")}</Link>;
  return (
    <PublicFrame title={d ? <><span className="mono mr-2 text-xs text-fg-subtle">#{d.item.number}</span>{d.item.title}</> : t("Task")} actions={back}>
      <PublicError error={data.error} />
      {data.isLoading ? <Skeleton rows={4} /> : d && (
        <div className="grid gap-4 lg:grid-cols-[minmax(0,1fr)_20rem]">
          <div className="flex min-w-0 flex-col gap-4">
            <Card title={t("Mô tả")}>{d.item.body ? <Markdown text={d.item.body} /> : <span className="text-sm text-fg-subtle">—</span>}</Card>
            {d.comments.length > 0 && (
              <Card title={t("Bình luận")}>
                <div className="divide-y divide-line">
                  {d.comments.map((c, i) => (
                    <div key={i} className="py-2 text-sm">
                      <div className="mb-1 flex gap-2 text-xs"><span className="font-medium">{c.author}</span><span className="text-fg-subtle">{day(c.created_at)}</span></div>
                      <Markdown text={c.body} />
                    </div>
                  ))}
                </div>
              </Card>
            )}
          </div>
          <Card>
            <div className="grid grid-cols-[minmax(6rem,auto)_minmax(0,1fr)] gap-x-3 gap-y-2 text-sm">
              <span className="text-fg-muted">{t("Trạng thái")}</span><span>{d.item.closed ? <Badge tone="emerald">{d.item.status}</Badge> : <Badge>{d.item.status}</Badge>}</span>
              <span className="text-fg-muted">{t("Người làm")}</span><span>{d.item.assignee ?? "—"}</span>
              {Object.entries(d.item.fields).map(([k, v]) => <Row key={k} label={k} value={v} />)}
              <span className="text-fg-muted">{t("Tạo")}</span><span>{day(d.item.created_at)}</span>
              <span className="text-fg-muted">{t("Cập nhật")}</span><span>{day(d.item.updated_at)}</span>
            </div>
          </Card>
        </div>
      )}
    </PublicFrame>
  );
}

function Row({ label, value }: { label: string; value: string }) {
  return <><span className="text-fg-muted">{label}</span><span className="min-w-0 break-words">{value}</span></>;
}
