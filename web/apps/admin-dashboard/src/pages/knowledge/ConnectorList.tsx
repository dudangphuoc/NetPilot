import type { ReactNode } from "react";
import { useQuery } from "@tanstack/react-query";
import { api, type ContextPack, type KnowledgeConnector } from "@copilot/client";
import { Badge, Empty, locale, RelTime, t, useWorkspaceId } from "@copilot/ui";
import { packLabel } from "./ContextFormat";
import { connectorKindLabel, connectorScopeLabel, runCounts, runStatusLabel, runTone, zoneTime, type ConnectorTest } from "./ConnectorFormat";

export type ConnectorActions = {
  tests: Record<string, ConnectorTest>;
  testing: ReadonlySet<string>;
  requested: ReadonlySet<string>;
  onRun: (c: KnowledgeConnector) => void;
  onTest: (c: KnowledgeConnector) => void;
  onEdit: (c: KnowledgeConnector) => void;
  onRuns: (c: KnowledgeConnector) => void;
  onPush: (c: KnowledgeConnector) => void;
  onDelete: (c: KnowledgeConnector) => void;
};

function Line({ label, children }: { label: string; children: ReactNode }) {
  return <div className="flex min-w-0 gap-1.5"><span className="shrink-0 text-fg-subtle">{label}</span><span className="min-w-0 break-words">{children}</span></div>;
}

function target(c: KnowledgeConnector): string {
  const x = c.config;
  if (c.kind === "s3") return [x.endpoint, x.bucket, x.prefix].filter(Boolean).join(" / ");
  if (c.kind === "git") return [x.provider || "github", x.repo, x.branch || "main", x.path].filter(Boolean).join(" · ");
  if (c.kind === "web") return `${x.mode === "sitemap" ? "sitemap" : "page"} · ${x.url ?? ""}`;
  return c.id;
}

function ConnectorRow({ c, a, packs }: { c: KnowledgeConnector; a: ConnectorActions; packs: Map<string, ContextPack> }) {
  const push = c.kind === "push";
  const run = c.lastRun;
  const test = a.tests[c.id];
  const busy = c.running || a.requested.has(c.id);
  return (
    <li className="flex flex-col gap-2 border-t border-line/60 px-4 py-3 first:border-t-0 md:flex-row md:items-start md:justify-between">
      <div className="min-w-0 flex-1 space-y-1">
        <div className="flex flex-wrap items-center gap-1.5">
          <span className="font-medium break-words">{c.name}</span>
          <Badge>{connectorKindLabel(c.kind)}</Badge>
          <Badge tone={c.scope === "instance" ? "violet" : c.scope === "private" ? "amber" : "slate"}>{connectorScopeLabel(c.scope)}</Badge>
          {c.running && <Badge tone="sky">{t("Đang chạy")}</Badge>}
          {!c.running && a.requested.has(c.id) && <Badge tone="sky">{t("Đang chờ chạy")}</Badge>}
          {!push && !c.enabled && <Badge>{t("Lịch đang tắt")}</Badge>}
        </div>
        <div className="space-y-0.5 text-xs text-fg-muted">
          <Line label={push ? "Id" : t("Nguồn")}><span className="mono break-all">{target(c)}</span></Line>
          {!push && <Line label={t("Lịch")}>{c.cron ? <><span className="mono">{c.cron}</span> · {c.timezone}</> : t("Thủ công")}</Line>}
          {!push && c.cron && c.enabled && <Line label={t("Lần chạy kế")}><span className="tabular-nums">{zoneTime(c.nextRunAt, c.timezone)}</span></Line>}
          {c.target === "context" && (
            <Line label={t("Đích")}><span className="break-words">→ {packs.has(c.contextPackId) ? packLabel(packs.get(c.contextPackId)!) : <span className="mono">{c.contextPackId.slice(0, 8)}</span>}</span></Line>
          )}
          <Line label={c.target === "context" ? t("Item") : t("Tài liệu")}><span className="tabular-nums">{c.documents.toLocaleString(locale())}</span></Line>
          {!push && (
            <Line label={t("Lần cuối")}>
              {run ? (
                <span className="inline-flex flex-wrap items-center gap-1">
                  <Badge tone={runTone[run.status as keyof typeof runTone] ?? "slate"}>{runStatusLabel(run.status)}</Badge>
                  <RelTime at={run.finishedAt ?? run.startedAt} />
                  <span className="tabular-nums">· {runCounts(run)}</span>
                </span>
              ) : t("Chưa chạy")}
            </Line>
          )}
          {!push && run?.error && <div className="text-danger break-words">{run.error}</div>}
        </div>
        {test && (
          <div className={test.ok ? "text-xs text-success break-words" : "text-xs text-danger break-words"}>
            {test.ok ? t("Đọc được nguồn · {n} tài liệu mẫu", { n: test.sample.length }) : test.message}
            {test.ok && test.sample.length > 0 && <ul className="mt-0.5 text-fg-muted">{test.sample.map((s) => <li key={s} className="mono break-all">{s}</li>)}</ul>}
          </div>
        )}
      </div>
      <div className="flex flex-wrap gap-1.5 md:max-w-[50%] md:justify-end">
        {!push && <button className="btn-ghost px-2 py-0.5 text-xs" disabled={busy} onClick={() => a.onRun(c)}>{t("Đồng bộ ngay")}</button>}
        {!push && <button className="btn-ghost px-2 py-0.5 text-xs" disabled={a.testing.has(c.id)} onClick={() => a.onTest(c)}>{a.testing.has(c.id) ? t("Đang kiểm tra…") : t("Kiểm tra")}</button>}
        {push && <button className="btn-ghost px-2 py-0.5 text-xs" onClick={() => a.onPush(c)}>{t("Cách đẩy tài liệu")}</button>}
        <button className="btn-ghost px-2 py-0.5 text-xs" onClick={() => a.onEdit(c)}>{t("Sửa")}</button>
        {!push && <button className="btn-ghost px-2 py-0.5 text-xs" onClick={() => a.onRuns(c)}>{t("Lịch sử")}</button>}
        <button className="btn-ghost px-2 py-0.5 text-xs text-danger" onClick={() => a.onDelete(c)}>{t("Xoá")}</button>
      </div>
    </li>
  );
}

export function ConnectorList({ connectors, actions, empty }: { connectors: KnowledgeConnector[]; actions: ConnectorActions; empty: string }) {
  const ws = useWorkspaceId();
  const anyContext = connectors.some((c) => c.target === "context");
  const list = useQuery({ queryKey: ["context-packs", ws], queryFn: () => api.context.listContextPacks({ workspaceId: ws }), enabled: anyContext });
  const packs = new Map((list.data?.packs ?? []).map((p) => [p.id, p]));
  return (
    <section className="card !p-0">
      {connectors.length === 0 ? <Empty>{empty}</Empty> : <ul>{connectors.map((c) => <ConnectorRow key={c.id} c={c} a={actions} packs={packs} />)}</ul>}
    </section>
  );
}
