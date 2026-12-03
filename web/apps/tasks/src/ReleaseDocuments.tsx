import { useState } from "react";
import { useNavigate } from "@tanstack/react-router";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { Sparkles } from "lucide-react";
import { api, errorMessage, type TaskRelease, type TaskReleaseDocument } from "@copilot/client";
import { Card, ConfirmDialog, ErrorBox, Field, RelTime, Skeleton, Tabs, t, useWorkspaceId } from "@copilot/ui";
import { Markdown } from "./Markdown";
import { RichTextEditor } from "./editor/RichTextEditor";
import { useProject } from "./ProjectScope";
import { useProjectCan } from "./projectCan";

export type ReleaseKind = { key: string; label: string };

type Bodies = Record<string, string>;

function bodiesOf(kinds: ReleaseKind[], docs: TaskReleaseDocument[]): Bodies {
  return Object.fromEntries(kinds.map((k) => [k.key, docs.find((d) => d.kind === k.key)?.body ?? ""]));
}

export function ReleaseDocuments({ release, kinds }: { release: TaskRelease; kinds: ReleaseKind[] }) {
  const ws = useWorkspaceId();
  const docs = useQuery({
    queryKey: ["task-release-docs", ws, release.id],
    queryFn: () => api.tasksHistory.listTaskReleaseDocuments({ workspaceId: ws, releaseId: release.id }),
    enabled: !!ws,
  });
  const [tab, setTab] = useState(kinds[0].key);
  const rows = docs.data?.documents ?? [];
  return (
    <Card title={t("Tài liệu release")}>
      <Tabs tabs={kinds.map((k) => ({ key: k.key, label: t(k.label) }))} value={tab} onChange={setTab} />
      <ErrorBox error={docs.error ? errorMessage(docs.error) : null} />
      {docs.isLoading ? <Skeleton rows={6} /> : release.status === "published"
        ? <Frozen doc={rows.find((d) => d.kind === tab)} fallback={tab === "changes" ? release.body : ""} />
        : <DraftDocs key={docs.dataUpdatedAt} release={release} kinds={kinds} docs={rows} tab={tab} />}
    </Card>
  );
}

export function ReleaseMeta({ release }: { release: TaskRelease }) {
  const ws = useWorkspaceId();
  const can = useProjectCan();
  const reload = useReleaseReload(release);
  const [title, setTitle] = useState(release.title);
  const [notes, setNotes] = useState(release.manualNotes);
  const dirty = title !== release.title || notes !== release.manualNotes;
  const save = useMutation({
    mutationFn: () => api.tasksHistory.saveTaskReleaseDraft({
      workspaceId: ws, projectId: release.projectId, version: release.version, title, body: release.body, manualNotes: notes, from: release.rangeFrom, to: release.rangeTo,
    }),
    onSuccess: (r) => reload(r.release),
  });
  return (
    <Card title={t("Bản nháp")}>
      <ErrorBox error={save.error ? errorMessage(save.error) : null} />
      <fieldset disabled={!can("tasks.write") || save.isPending} className="space-y-3">
        <Field label={t("Tiêu đề")}><input className="input" value={title} onChange={(e) => setTitle(e.target.value)} /></Field>
        <Field label={t("Ghi chú tay")}><textarea className="input min-h-20" value={notes} onChange={(e) => setNotes(e.target.value)} /></Field>
        <div className="flex justify-end gap-2">
          <button className="btn-ghost" disabled={!dirty} onClick={() => { setTitle(release.title); setNotes(release.manualNotes); }}>{t("Huỷ")}</button>
          <button className="btn-primary" disabled={!dirty} onClick={() => save.mutate()}>{t("Lưu")}</button>
        </div>
      </fieldset>
    </Card>
  );
}

function Frozen({ doc, fallback }: { doc?: TaskReleaseDocument; fallback: string }) {
  const body = doc?.body || fallback;
  return body ? <Markdown text={body} /> : <div className="text-sm text-fg-subtle">{t("Release này không có tài liệu loại này.")}</div>;
}

function useReleaseReload(release: TaskRelease) {
  const ws = useWorkspaceId();
  const queries = useQueryClient();
  const navigate = useNavigate();
  const projectId = useProject().id;
  return (next?: TaskRelease) => {
    void queries.invalidateQueries({ queryKey: ["task-releases", ws] });
    void queries.invalidateQueries({ queryKey: ["task-release-docs", ws] });
    if (next && next.id !== release.id) void navigate({ to: "/p/$projectId/releases/$releaseId", params: { projectId, releaseId: next.id } });
    else void queries.invalidateQueries({ queryKey: ["task-release", ws, release.id] });
  };
}

function DraftDocs({ release, kinds, docs, tab }: { release: TaskRelease; kinds: ReleaseKind[]; docs: TaskReleaseDocument[]; tab: string }) {
  const ws = useWorkspaceId();
  const can = useProjectCan();
  const reload = useReleaseReload(release);
  const saved = bodiesOf(kinds, docs);
  const [bodies, setBodies] = useState<Bodies>(saved);
  const [instructions, setInstructions] = useState("");
  const [confirming, setConfirming] = useState(false);
  const dirty = kinds.some((k) => bodies[k.key] !== saved[k.key]);
  const base = { workspaceId: ws, projectId: release.projectId, version: release.version, from: release.rangeFrom, to: release.rangeTo, manualNotes: release.manualNotes, instructions };
  const save = useMutation({
    mutationFn: async () => {
      for (const k of kinds) if (bodies[k.key] !== saved[k.key]) await api.tasksHistory.saveTaskReleaseDocument({ workspaceId: ws, releaseId: release.id, kind: k.key, body: bodies[k.key] });
    },
    onSuccess: () => reload(),
  });
  const draft = useMutation({
    mutationFn: async (which: string[]) => {
      let last: TaskRelease | undefined;
      for (const kind of which) last = (await api.tasksHistory.draftTaskRelease({ ...base, kind })).release ?? last;
      return last;
    },
    onSuccess: (r) => reload(r),
  });
  const publish = useMutation({
    mutationFn: () => api.tasksHistory.publishTaskRelease({ workspaceId: ws, id: release.id }),
    onSuccess: (r) => { setConfirming(false); reload(r.release); },
  });
  const error = save.error ?? draft.error ?? publish.error;
  const busy = save.isPending || draft.isPending || publish.isPending;
  const writable = can("tasks.write");
  const label = t(kinds.find((k) => k.key === tab)?.label ?? tab);
  const doc = docs.find((d) => d.kind === tab);
  return <>
    <ErrorBox error={error ? errorMessage(error) : null} />
    <fieldset disabled={!writable || busy} className="space-y-3">
      <RichTextEditor value={bodies[tab] ?? ""} onChange={(v) => setBodies((b) => ({ ...b, [tab]: v }))} tall />
      {doc?.updatedAt && <div className="text-xs text-fg-subtle">{t("Cập nhật")} <RelTime at={doc.updatedAt} /></div>}
      <div className="flex flex-wrap items-end gap-2">
        <div className="min-w-48 flex-1"><Field label={t("Yêu cầu thêm cho Copilot (tuỳ chọn)")}><input className="input" value={instructions} onChange={(e) => setInstructions(e.target.value)} /></Field></div>
        <button className="btn-ghost" onClick={() => draft.mutate([tab])}><Sparkles size={14} />{t("Copilot soạn {doc}", { doc: label })}</button>
        <button className="btn-ghost" onClick={() => draft.mutate(kinds.map((k) => k.key))}><Sparkles size={14} />{t("Copilot soạn cả ba")}</button>
      </div>
    </fieldset>
    {draft.isPending && <div className="mt-2 text-xs text-fg-subtle">{t("Copilot đang soạn…")}</div>}
    {!draft.isPending && dirty && <div className="mt-2 text-xs text-fg-subtle">{t("Nhờ Copilot soạn sẽ thay nội dung hiện tại.")}</div>}
    <div className="mt-3 flex flex-wrap justify-end gap-2">
      <button className="btn-ghost" disabled={!writable || !dirty || busy} onClick={() => setBodies(saved)}>{t("Huỷ")}</button>
      <button className="btn-primary" disabled={!writable || !dirty || busy} onClick={() => save.mutate()}>{t("Lưu nháp")}</button>
      {can("tasks.admin") && (
        <button className="btn-danger" disabled={dirty || busy || !(saved.changes || release.body).trim()} title={dirty ? t("Lưu trước khi publish") : undefined} onClick={() => setConfirming(true)}>{t("Publish cả ba")}</button>
      )}
    </div>
    {confirming && (
      <ConfirmDialog title={t("Publish release {v}?", { v: release.version })} action={t("Publish")} confirmText={release.version} busy={publish.isPending}
        onConfirm={() => publish.mutate()} onClose={() => setConfirming(false)}>
        {t("Publish cả ba tài liệu một lượt; bản publish không sửa được, muốn đổi về sau phải tạo bản sửa mới của cùng phiên bản.")}
      </ConfirmDialog>
    )}
  </>;
}
