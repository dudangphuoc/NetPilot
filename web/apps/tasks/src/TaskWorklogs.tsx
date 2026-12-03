import { useState } from "react";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { timestampDate, timestampFromDate } from "@bufbuild/protobuf/wkt";
import { api, errorMessage, type TaskWorklog } from "@copilot/client";
import { Empty, ErrorBox, Field, Skeleton, t, useWorkspaceId } from "@copilot/ui";
import { SourceBadge } from "./SourceBadge";
import { PushRefused } from "./TaskComments";
import { useProjectCan } from "./projectCan";

const hoursOf = (seconds: number) => Math.round((seconds / 3600) * 100) / 100;

function today(): string {
  const d = new Date();
  return `${d.getFullYear()}-${String(d.getMonth() + 1).padStart(2, "0")}-${String(d.getDate()).padStart(2, "0")}`;
}

export function TaskWorklogs({ itemId }: { itemId: string }) {
  const ws = useWorkspaceId();
  const can = useProjectCan();
  const logs = useQuery({ queryKey: ["task-worklogs", ws, itemId], queryFn: () => api.tasks.listTaskWorklogs({ workspaceId: ws, itemId, limit: 1000 }), enabled: !!ws });
  const rows = logs.data?.worklogs ?? [];
  const total = rows.reduce((sum, w) => sum + w.seconds, 0);
  return (
    <div>
      <ErrorBox error={logs.error ? errorMessage(logs.error) : null} />
      {logs.isLoading ? <Skeleton /> : rows.length === 0 ? <Empty>{t("Chưa ghi giờ nào.")}</Empty> : (
        <>
          <div className="mb-2 text-sm">{t("Tổng: {h} giờ", { h: hoursOf(total) })}</div>
          <ol className="space-y-2 text-sm">{rows.map((w) => <Worklog key={w.id} log={w} />)}</ol>
        </>
      )}
      {can("tasks.write") && <WorklogForm itemId={itemId} />}
    </div>
  );
}

function Worklog({ log }: { log: TaskWorklog }) {
  return (
    <li className="border-t border-line pt-2 first:border-t-0 first:pt-0">
      <div className="flex flex-wrap items-center gap-2 text-xs text-fg-muted">
        <span className="font-medium text-fg">{t("{h} giờ", { h: hoursOf(log.seconds) })}</span>
        <span>{log.startedAt ? timestampDate(log.startedAt).toLocaleDateString() : "—"}</span>
        <span>{log.personName || t("Không rõ người làm")}</span>
        <span className="ml-auto"><SourceBadge source={log.source} externalId={log.externalId} /></span>
      </div>
      {log.note && <div className="mt-1 whitespace-pre-wrap text-xs">{log.note}</div>}
      <PushRefused error={log.pushError} />
    </li>
  );
}

function WorklogForm({ itemId }: { itemId: string }) {
  const ws = useWorkspaceId();
  const queries = useQueryClient();
  const [hours, setHours] = useState("");
  const [day, setDay] = useState(today);
  const [note, setNote] = useState("");
  const seconds = Math.round(Number(hours) * 3600);
  const valid = /^\d+(\.\d+)?$/.test(hours.trim()) && seconds >= 60 && !!day;
  const add = useMutation({
    mutationFn: () => api.tasks.addTaskWorklog({ workspaceId: ws, itemId, seconds, startedAt: timestampFromDate(new Date(`${day}T12:00:00`)), note }),
    onSuccess: () => { setHours(""); setNote(""); void queries.invalidateQueries({ queryKey: ["task-worklogs", ws, itemId] }); },
  });
  return (
    <form className="mt-3 grid grid-cols-2 gap-2" onSubmit={(e) => { e.preventDefault(); if (valid) add.mutate(); }}>
      <div className="col-span-2"><ErrorBox error={add.error ? errorMessage(add.error) : null} /></div>
      <Field label={t("Số giờ")}><input className="input" type="number" min="0" step="any" value={hours} onChange={(e) => setHours(e.target.value)} /></Field>
      <Field label={t("Ngày làm")}><input className="input" type="date" value={day} onChange={(e) => setDay(e.target.value)} /></Field>
      <div className="col-span-2"><Field label={t("Ghi chú")}><input className="input" maxLength={10000} value={note} onChange={(e) => setNote(e.target.value)} /></Field></div>
      <div className="col-span-2 flex justify-end"><button className="btn-primary" disabled={!valid || add.isPending}>{t("Ghi giờ")}</button></div>
    </form>
  );
}
