import { useState } from "react";
import { useMutation, useQueryClient } from "@tanstack/react-query";
import { api, errorMessage, type GetWorkspaceStoreResponse, type KnowledgeQuota } from "@copilot/client";
import { Badge, Card, ErrorBox, Field, locale, t, useWorkspaceId } from "@copilot/ui";
import { bytesToMb, formatBytes, mbToBytes } from "./format";
import { Meter } from "./Meter";

function Usage({ label, used, limit, format }: { label: string; used: number; limit: number; format: (n: number) => string }) {
  return (
    <div className="space-y-1.5">
      <div className="flex flex-wrap items-baseline justify-between gap-x-2 text-sm">
        <span className="text-fg-muted">{label}</span>
        <span className="tabular-nums"><span className="font-semibold">{format(used)}</span> / {limit > 0 ? format(limit) : t("không giới hạn")}</span>
      </div>
      {limit > 0 ? <Meter value={used} max={limit} label={label} /> : <div className="h-2 rounded-full bg-surface-2" />}
    </div>
  );
}

function QuotaEditor({ title, value, busy, onSave, onClear, note }: {
  title: string; value: KnowledgeQuota | undefined; busy: boolean; onSave: (chunks: bigint, bytes: bigint) => void; onClear?: () => void; note?: string;
}) {
  const [chunks, setChunks] = useState(String(Number(value?.maxChunks ?? 0n)));
  const initialMb = bytesToMb(value?.maxPackBytes ?? 0n);
  const [mb, setMb] = useState(initialMb);
  const valid = /^\d+$/.test(chunks.trim()) && mb.trim() !== "" && Number.isFinite(Number(mb)) && Number(mb) >= 0;
  return (
    <div className="space-y-2 rounded-md border border-line p-3">
      <div className="flex flex-wrap items-center justify-between gap-2"><div className="text-sm font-medium">{title}</div>{note && <Badge>{note}</Badge>}</div>
      <div className="grid gap-2 sm:grid-cols-2">
        <Field label={t("Số chunk tối đa")}><input className="input tabular-nums" inputMode="numeric" value={chunks} onChange={(e) => setChunks(e.target.value)} /></Field>
        <Field label={t("Dung lượng gói tối đa (MB)")}><input className="input tabular-nums" inputMode="decimal" value={mb} onChange={(e) => setMb(e.target.value)} /></Field>
      </div>
      <p className="text-xs text-fg-muted">{t("0 = không giới hạn.")}</p>
      <div className="flex flex-wrap gap-2">
        <button className="btn-primary" disabled={!valid || busy} onClick={() => onSave(BigInt(chunks.trim()), mb.trim() === initialMb ? value?.maxPackBytes ?? 0n : mbToBytes(mb))}>{t("Lưu")}</button>
        {onClear && <button className="btn-ghost" disabled={busy} onClick={onClear}>{t("Dùng mặc định")}</button>}
      </div>
    </div>
  );
}

const key = (q: KnowledgeQuota | undefined) => (q ? `${q.maxChunks}-${q.maxPackBytes}` : "none");

export function QuotaCard({ data, admin }: { data: GetWorkspaceStoreResponse | undefined; admin: boolean }) {
  const ws = useWorkspaceId();
  const queries = useQueryClient();
  const save = useMutation({
    mutationFn: (x: { workspaceId: string; chunks?: bigint; bytes?: bigint; clear?: boolean }) =>
      api.knowledge.setQuota({ workspaceId: x.workspaceId, clear: x.clear ?? false, quota: x.clear ? undefined : { maxChunks: x.chunks ?? 0n, maxPackBytes: x.bytes ?? 0n } }),
    onSuccess: () => queries.invalidateQueries({ queryKey: ["kb-store"] }),
  });
  const status = data?.status;
  const quota = data?.quota;
  const own = data?.workspaceQuota;
  return (
    <Card title={t("Dung lượng và hạn mức")} actions={<Badge tone={own ? "sky" : "slate"}>{own ? t("Hạn mức riêng") : t("Hạn mức mặc định")}</Badge>}>
      <div className="space-y-3">
        <Usage label="Chunk" used={Number(status?.chunks ?? 0n)} limit={Number(quota?.maxChunks ?? 0n)} format={(n) => n.toLocaleString(locale())} />
        <Usage label={t("Dung lượng gói chunk")} used={Number(status?.packBytes ?? 0n)} limit={Number(quota?.maxPackBytes ?? 0n)} format={formatBytes} />
      </div>
      {admin && (
        <div className="mt-4 space-y-3 border-t border-line pt-3">
          <ErrorBox error={save.error ? errorMessage(save.error) : null} />
          <QuotaEditor key={`ws-${key(own ?? data?.instanceDefault)}`} title={t("Hạn mức của workspace này")} value={own ?? data?.instanceDefault} busy={save.isPending}
            note={own ? undefined : t("đang theo mặc định")}
            onSave={(chunks, bytes) => save.mutate({ workspaceId: ws, chunks, bytes })}
            onClear={own ? () => save.mutate({ workspaceId: ws, clear: true }) : undefined} />
          <QuotaEditor key={`def-${key(data?.instanceDefault)}`} title={t("Hạn mức mặc định (mọi workspace)")} value={data?.instanceDefault} busy={save.isPending}
            onSave={(chunks, bytes) => save.mutate({ workspaceId: "", chunks, bytes })} />
        </div>
      )}
    </Card>
  );
}
