import { useState } from "react";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { api, errorMessage, type ProjectBotJob } from "@copilot/client";
import { Card, Empty, ErrorBox, Field, InfoTip, RelTime, Skeleton, StatusBadge, t } from "@copilot/ui";
import { useProject } from "./ProjectScope";

const kinds: { key: string; label: string; hint: string; cron: string }[] = [
  { key: "daily_digest", label: "Tóm tắt hằng ngày", hint: "Tóm tắt thay đổi trong 24 giờ qua và các rủi ro (quá hạn, bị chặn, chưa giao) vào thread BOT.", cron: "0 9 * * 1-5" },
  { key: "triage", label: "Phân loại item mới", hint: "Đề xuất Status, độ ưu tiên và các trường cho task mới trong 24 giờ qua, ghi lý do bằng bình luận.", cron: "0 * * * *" },
  { key: "pr_review", label: "Review pull request", hint: "Review các pull request đang mở liên kết với task, tóm tắt kết quả bằng bình luận trên task.", cron: "0 */2 * * *" },
  { key: "release_draft", label: "Soạn bản nháp release", hint: "Cài đặt JSON: version, instructions.", cron: "0 8 * * 5" },
  { key: "sprint_report", label: "Báo cáo iteration", hint: "Cài đặt JSON: template_id (bắt buộc), iteration_id.", cron: "0 17 * * 5" },
  { key: "weekly_report", label: "Báo cáo tuần", hint: "Cài đặt JSON: layout_key, period_days (7 hoặc 14).", cron: "0 17 * * 5" },
];

export { kinds as botKinds };

export function ProjectSettingsBot() {
  const project = useProject();
  const jobs = useQuery({ queryKey: ["project-bot-jobs", project.id], queryFn: () => api.tasks.listProjectBotJobs({ projectId: project.id }) });
  return <>
    <Card title={<>{t("Việc theo lịch của BOT")}<InfoTip label={t("Hướng dẫn")}>{t("BOT chạy bằng provider AI của project và trả lời trong thread BOT. Cron 5 trường, cách nhau ít nhất 15 phút.")}</InfoTip></>}>
      <ErrorBox error={jobs.error ? errorMessage(jobs.error) : null} />
      {jobs.isLoading ? <Skeleton rows={5} /> : (
        <div className="divide-y divide-line">
          {kinds.map((k) => {
            const saved = jobs.data?.jobs.find((j) => j.kind === k.key);
            return <JobRow key={k.key + (saved?.updatedAt?.seconds ?? "")} kind={k} saved={saved} />;
          })}
        </div>
      )}
    </Card>
    <BotRuns />
  </>;
}

function JobRow({ kind, saved }: { kind: (typeof kinds)[number]; saved?: ProjectBotJob }) {
  const project = useProject();
  const queries = useQueryClient();
  const [enabled, setEnabled] = useState(saved?.enabled ?? false);
  const [cron, setCron] = useState(saved?.cron ?? kind.cron);
  const [timezone, setTimezone] = useState(saved?.timezone || Intl.DateTimeFormat().resolvedOptions().timeZone);
  const [settings, setSettings] = useState(saved?.settingsJson || "{}");
  const save = useMutation({
    mutationFn: () => api.tasks.saveProjectBotJob({ projectId: project.id, kind: kind.key, cron: cron.trim(), timezone: timezone.trim(), enabled, settingsJson: settings.trim() || "{}" }),
    onSuccess: () => void queries.invalidateQueries({ queryKey: ["project-bot-jobs", project.id] }),
  });
  const run = useMutation({
    mutationFn: () => api.tasks.runProjectBot({ projectId: project.id, kind: kind.key }),
    onSuccess: () => void queries.invalidateQueries({ queryKey: ["project-bot-runs", project.id] }),
  });
  const error = save.error ?? run.error;
  return (
    <form className="space-y-2 py-3 text-sm" onSubmit={(e) => { e.preventDefault(); save.mutate(); }}>
      <div className="flex min-h-9 flex-wrap items-center gap-2">
        <div className="flex min-w-0 flex-1 items-center gap-1.5">
          <label className="flex min-w-0 items-center gap-2 font-medium">
            <input type="checkbox" checked={enabled} onChange={(e) => setEnabled(e.target.checked)} />{t(kind.label)}
          </label>
          <InfoTip label={t("Hướng dẫn")}>{t(kind.hint)}</InfoTip>
        </div>
        {saved?.enabled && saved.nextRunAt && <span className="text-xs text-fg-subtle">{t("Lần chạy tới")} <RelTime at={saved.nextRunAt} /></span>}
        <button type="button" className="btn-ghost" disabled={run.isPending} onClick={() => run.mutate()}>{t("Chạy ngay")}</button>
        <button className="btn-primary" disabled={!cron.trim() || save.isPending}>{t("Lưu")}</button>
      </div>
      <div className="form-grid">
        <Field label={t("Cron")}><input className="input mono" value={cron} onChange={(e) => setCron(e.target.value)} /></Field>
        <Field label={t("Múi giờ")}><input className="input mono" value={timezone} onChange={(e) => setTimezone(e.target.value)} /></Field>
      </div>
      {(kind.key === "release_draft" || kind.key === "sprint_report" || kind.key === "weekly_report") && (
        <Field label={t("Cài đặt (JSON)")}><textarea className="input mono h-20" value={settings} onChange={(e) => setSettings(e.target.value)} /></Field>
      )}
      <ErrorBox error={error ? errorMessage(error) : null} />
      {run.isSuccess && <div className="text-xs text-success">{t("Đã xếp lượt chạy. Xem kết quả ở Lượt chạy gần đây.")}</div>}
    </form>
  );
}

function BotRuns() {
  const project = useProject();
  const runs = useQuery({ queryKey: ["project-bot-runs", project.id], queryFn: () => api.tasks.listProjectBotRuns({ projectId: project.id }), refetchInterval: 10_000 });
  const rows = runs.data?.runs ?? [];
  return (
    <Card title={t("Lượt chạy gần đây")}>
      <ErrorBox error={runs.error ? errorMessage(runs.error) : null} />
      {runs.isLoading ? <Skeleton rows={3} /> : rows.length === 0 ? <Empty>{t("BOT chưa chạy lần nào.")}</Empty> : (
        <div className="divide-y divide-line">
          {rows.map((r) => (
            <div key={r.id} className="space-y-1 py-2 text-sm">
              <div className="flex flex-wrap items-center gap-2">
                <span className="min-w-0 flex-1 font-medium">{t(kinds.find((k) => k.key === r.kind)?.label ?? r.kind)}</span>
                <span className="text-xs text-fg-subtle">{r.trigger === "manual" ? t("Thủ công") : t("Theo lịch")} · <RelTime at={r.createdAt} /></span>
                <StatusBadge status={r.status} />
              </div>
              {r.error && <div className="text-xs text-danger">{r.error}</div>}
              {r.answer && <div className="line-clamp-3 whitespace-pre-wrap text-xs text-fg-muted">{r.answer}</div>}
            </div>
          ))}
        </div>
      )}
    </Card>
  );
}
