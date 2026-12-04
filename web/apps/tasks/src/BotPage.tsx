import { Link } from "@tanstack/react-router";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { Bot, Play } from "lucide-react";
import { api, errorMessage } from "@copilot/client";
import { Card, Empty, ErrorBox, PageHeader, RelTime, Skeleton, StatusBadge, t, useSession } from "@copilot/ui";
import { BotChat } from "./ChatWidget";
import { isIntegrationsAdmin, isProjectAdmin } from "./features";
import { Markdown } from "./Markdown";
import { useProject } from "./ProjectScope";
import { botKinds } from "./ProjectSettingsBot";
import { useProjectCan } from "./projectCan";

const label = (kind: string) => t(botKinds.find((k) => k.key === kind)?.label ?? kind);

export function BotPage() {
  const project = useProject();
  const { me } = useSession();
  return (
    <div className="page">
      <div className="page-body">
      <PageHeader title={t("BOT")} actions={isProjectAdmin(project.myRole) && isIntegrationsAdmin(me) && (
        <Link to="/settings/$section" params={{ section: "bot" }} search={{ project: project.id }} className="btn-ghost">{t("Cài đặt BOT")}</Link>
      )}>
        {t("BOT của {name} chạy bằng provider AI của project, đọc và cập nhật task qua plugin task.", { name: project.name })}
      </PageHeader>
      <div className="grid items-start gap-4 xl:grid-cols-[minmax(0,1fr)_24rem]">
        <div className="flex min-w-0 flex-col gap-4">
          <BotChat project={project} />
          <BotThread />
        </div>
        <BotJobs />
      </div>
      </div>
    </div>
  );
}

function BotJobs() {
  const project = useProject();
  const can = useProjectCan();
  const queries = useQueryClient();
  const jobs = useQuery({ queryKey: ["project-bot-jobs", project.id], queryFn: () => api.tasks.listProjectBotJobs({ projectId: project.id }) });
  const run = useMutation({
    mutationFn: (kind: string) => api.tasks.runProjectBot({ projectId: project.id, kind }),
    onSuccess: () => void queries.invalidateQueries({ queryKey: ["project-bot-runs", project.id] }),
  });
  return (
    <Card title={t("Việc của BOT")}>
      <ErrorBox error={jobs.error ? errorMessage(jobs.error) : run.error ? errorMessage(run.error) : null} />
      {jobs.isLoading ? <Skeleton rows={5} /> : (
        <div className="divide-y divide-line">
          {botKinds.map((k) => {
            const job = jobs.data?.jobs.find((j) => j.kind === k.key);
            return (
              <div key={k.key} className="flex items-center gap-2 py-2 text-sm">
                <div className="min-w-0 flex-1">
                  <div className="font-medium">{t(k.label)}</div>
                  <div className="text-xs text-fg-subtle">
                    {job?.enabled ? <>{t("Theo lịch")} <span className="mono">{job.cron}</span>{job.nextRunAt && <> · <RelTime at={job.nextRunAt} /></>}</> : t("Chưa bật lịch")}
                  </div>
                </div>
                {can("tasks.write") && (
                  <button className="btn-ghost px-2" disabled={run.isPending} onClick={() => run.mutate(k.key)} title={t("Chạy ngay")} aria-label={t("Chạy ngay")}><Play size={14} /></button>
                )}
              </div>
            );
          })}
        </div>
      )}
      {run.isSuccess && <div className="mt-2 text-xs text-success">{t("Đã xếp lượt chạy. Xem kết quả ở Lượt chạy gần đây.")}</div>}
    </Card>
  );
}

function BotThread() {
  const project = useProject();
  const runs = useQuery({ queryKey: ["project-bot-runs", project.id], queryFn: () => api.tasks.listProjectBotRuns({ projectId: project.id }), refetchInterval: 10_000 });
  const rows = runs.data?.runs ?? [];
  return (
    <Card title={<span className="flex items-center gap-2"><Bot size={16} />{t("Lượt chạy gần đây")}</span>}>
      <ErrorBox error={runs.error ? errorMessage(runs.error) : null} />
      {runs.isLoading ? <Skeleton rows={4} /> : rows.length === 0 ? <Empty>{t("BOT chưa chạy lần nào.")}</Empty> : (
        <div className="space-y-3">
          {rows.map((r) => (
            <div key={r.id} className="rounded-md border border-line p-3 text-sm">
              <div className="mb-1 flex flex-wrap items-center gap-2">
                <span className="min-w-0 flex-1 font-medium">{label(r.kind)}</span>
                <span className="text-xs text-fg-subtle">{r.trigger === "manual" ? t("Thủ công") : t("Theo lịch")} · <RelTime at={r.createdAt} /></span>
                <StatusBadge status={r.status} />
              </div>
              {r.error && <div className="text-xs text-danger">{r.error}</div>}
              {r.answer && <Markdown text={r.answer} />}
            </div>
          ))}
        </div>
      )}
    </Card>
  );
}
