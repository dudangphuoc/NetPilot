import { useState, type ReactNode } from "react";
import { Link, useNavigate } from "@tanstack/react-router";
import { useMutation, useQuery } from "@tanstack/react-query";
import { timestampDate, timestampFromDate, type Timestamp } from "@bufbuild/protobuf/wkt";
import { Sparkles } from "lucide-react";
import { api, errorMessage, type CollectTaskReleaseResponse, type TaskRelease } from "@copilot/client";
import { Badge, Card, Empty, ErrorBox, Field, locale, PageHeader, RelTime, Skeleton, t, useCan, useWorkspaceId } from "@copilot/ui";
import { useProjects } from "./taskData";

export function day(ts?: Timestamp): string {
  return ts ? timestampDate(ts).toLocaleDateString(locale()) : "—";
}

function startOf(value: string): Timestamp | undefined {
  return value ? timestampFromDate(new Date(`${value}T00:00:00Z`)) : undefined;
}

function endOf(value: string): Timestamp | undefined {
  if (!value) return undefined;
  const d = new Date(`${value}T00:00:00Z`);
  d.setUTCDate(d.getUTCDate() + 1);
  return timestampFromDate(d);
}

export function ReleaseBadge({ release }: { release: TaskRelease }) {
  return release.status === "published" ? <Badge tone="emerald">{t("Đã publish · bản {n}", { n: release.revision })}</Badge> : <Badge tone="amber">{t("Nháp")}</Badge>;
}

export function ReleasesPage() {
  const ws = useWorkspaceId();
  const can = useCan();
  const projects = useProjects();
  const [projectId, setProjectId] = useState("");
  const [composing, setComposing] = useState(false);
  const releases = useQuery({
    queryKey: ["task-releases", ws, projectId],
    queryFn: () => api.tasksHistory.listTaskReleases({ workspaceId: ws, projectId, limit: 100 }),
    enabled: !!ws,
  });
  const rows = releases.data?.releases ?? [];
  const projectName = (id: string) => projects.find((p) => p.id === id)?.key ?? "";
  return (
    <div className="min-h-0 flex-1 overflow-y-auto p-4">
      <PageHeader title={t("Release")} actions={can("tasks.write") && !composing && <button className="btn-primary" onClick={() => setComposing(true)}>{t("Release mới")}</button>}>
        {t("Gom PR đã merge, task và quyết định trong khoảng thời gian thành ghi chú release; publish rồi thì không đổi.")}
      </PageHeader>
      <select className="input mb-3 w-auto" value={projectId} onChange={(e) => setProjectId(e.target.value)} aria-label={t("Dự án")}>
        <option value="">{t("Mọi dự án")}</option>
        {projects.map((p) => <option key={p.id} value={p.id}>{p.key} · {p.name}</option>)}
      </select>
      {composing && <Composer projectId={projectId} onClose={() => setComposing(false)} />}
      <ErrorBox error={releases.error ? errorMessage(releases.error) : null} />
      {releases.isLoading ? <Skeleton rows={5} /> : rows.length === 0 ? <Empty>{t("Chưa có release nào.")}</Empty> : (
        <div className="space-y-2">
          {rows.map((r) => (
            <Link key={r.id} to="/releases/$releaseId" params={{ releaseId: r.id }} className="block rounded-md border border-line bg-surface p-3 text-sm hover:bg-surface-2">
              <div className="flex flex-wrap items-center gap-2">
                <span className="mono font-semibold">{r.version}</span>
                <ReleaseBadge release={r} />
                {r.projectId && <span className="mono text-xs text-fg-muted">{projectName(r.projectId)}</span>}
                <span className="min-w-0 flex-1 truncate">{r.title}</span>
                <span className="text-xs text-fg-subtle"><RelTime at={r.publishedAt ?? r.updatedAt} /></span>
              </div>
              <div className="mt-1 text-xs text-fg-muted">{day(r.rangeFrom)} → {day(r.rangeTo)} · {t("{n} PR", { n: r.pullRequests.length })} · {t("{n} task", { n: r.tasks.length })}</div>
            </Link>
          ))}
        </div>
      )}
    </div>
  );
}

function Composer({ projectId, onClose }: { projectId: string; onClose: () => void }) {
  const ws = useWorkspaceId();
  const navigate = useNavigate();
  const [from, setFrom] = useState("");
  const [to, setTo] = useState("");
  const [version, setVersion] = useState("");
  const [title, setTitle] = useState("");
  const [notes, setNotes] = useState("");
  const [instructions, setInstructions] = useState("");
  const [collected, setCollected] = useState<CollectTaskReleaseResponse | null>(null);
  const range = () => ({ from: collected?.from ?? startOf(from), to: collected?.to ?? endOf(to) });
  const collect = useMutation({
    mutationFn: () => api.tasksHistory.collectTaskRelease({ workspaceId: ws, projectId, from: startOf(from), to: endOf(to) }),
    onSuccess: (c) => { setCollected(c); if (!version) setVersion(c.suggestedVersion); },
  });
  const open = (r: { release?: TaskRelease }) => { if (r.release) void navigate({ to: "/releases/$releaseId", params: { releaseId: r.release.id } }); };
  const save = useMutation({
    mutationFn: () => api.tasksHistory.saveTaskReleaseDraft({ workspaceId: ws, projectId, version, title, body: "", manualNotes: notes, ...range() }),
    onSuccess: open,
  });
  const draft = useMutation({
    mutationFn: () => api.tasksHistory.draftTaskRelease({ workspaceId: ws, projectId, version, manualNotes: notes, instructions, ...range() }),
    onSuccess: open,
  });
  const error = collect.error ?? save.error ?? draft.error;
  const busy = collect.isPending || save.isPending || draft.isPending;
  return (
    <Card title={t("Release mới")} className="mb-4" actions={<button className="btn-ghost" onClick={onClose}>{t("Đóng")}</button>}>
      <ErrorBox error={error ? errorMessage(error) : null} />
      <div className="grid gap-3 sm:grid-cols-3">
        <Field label={t("Từ ngày (trống: sau release trước)")}><input className="input" type="date" value={from} onChange={(e) => { setFrom(e.target.value); setCollected(null); }} /></Field>
        <Field label={t("Đến ngày (trống: hôm nay)")}><input className="input" type="date" value={to} onChange={(e) => { setTo(e.target.value); setCollected(null); }} /></Field>
        <div className="flex items-end"><button className="btn-ghost w-full" disabled={busy} onClick={() => collect.mutate()}>{collect.isPending ? t("Đang gom…") : t("Gom dữ liệu")}</button></div>
      </div>
      {collected && <Collected data={collected} />}
      {collected && (
        <div className="mt-3 grid gap-3 sm:grid-cols-2">
          <Field label={t("Phiên bản")}><input className="input mono" value={version} onChange={(e) => setVersion(e.target.value)} /></Field>
          <Field label={t("Tiêu đề (trống: Release <phiên bản>)")}><input className="input" value={title} onChange={(e) => setTitle(e.target.value)} /></Field>
          <div className="sm:col-span-2"><Field label={t("Ghi chú tay (đưa vào bản nháp)")}><textarea className="input min-h-20" value={notes} onChange={(e) => setNotes(e.target.value)} /></Field></div>
          <div className="sm:col-span-2"><Field label={t("Yêu cầu thêm cho Copilot (tuỳ chọn)")}><input className="input" value={instructions} onChange={(e) => setInstructions(e.target.value)} /></Field></div>
        </div>
      )}
      {collected && (
        <div className="mt-3 flex flex-wrap justify-end gap-2">
          <button className="btn-ghost" disabled={busy || !version.trim()} onClick={() => save.mutate()}>{t("Tạo nháp trống")}</button>
          <button className="btn-primary" disabled={busy || !version.trim()} onClick={() => draft.mutate()}><Sparkles size={14} />{draft.isPending ? t("Copilot đang soạn…") : t("Nhờ Copilot soạn")}</button>
        </div>
      )}
    </Card>
  );
}

function Collected({ data }: { data: CollectTaskReleaseResponse }) {
  return (
    <div className="mt-3 space-y-3 rounded-md border border-line p-3 text-sm">
      <div className="text-xs text-fg-muted">
        {day(data.from)} → {day(data.to)}{data.previousVersion && ` · ${t("bản trước: {v}", { v: data.previousVersion })}`}
      </div>
      <Section title={t("PR đã merge ({n})", { n: data.pullRequests.length })}>
        {data.pullRequests.map((p) => (
          <li key={`${p.repo}#${p.number}`}><a className="mono text-xs text-primary hover:underline" href={p.url} target="_blank" rel="noopener noreferrer">{p.repo}#{p.number}</a> {p.title}</li>
        ))}
      </Section>
      <Section title={t("Task thay đổi ({n})", { n: data.tasks.length })}>
        {data.tasks.map((task) => <li key={task.itemId}><span className="mono text-xs text-fg-muted">{task.key}</span> {task.summary}</li>)}
      </Section>
      <Section title={t("Quyết định ({n})", { n: data.decisions.length })}>
        {data.decisions.map((d) => <li key={d.id} className="line-clamp-2">{d.body}</li>)}
      </Section>
    </div>
  );
}

function Section({ title, children }: { title: string; children: ReactNode[] }) {
  return (
    <div>
      <div className="mb-1 text-xs font-semibold uppercase tracking-wide text-fg-subtle">{title}</div>
      {children.length === 0 ? <div className="text-xs text-fg-subtle">—</div> : <ul className="max-h-48 space-y-1 overflow-y-auto">{children}</ul>}
    </div>
  );
}
