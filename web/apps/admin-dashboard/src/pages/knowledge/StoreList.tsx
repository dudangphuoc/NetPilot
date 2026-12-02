import type { ReactNode } from "react";
import type { KnowledgeStore } from "@copilot/client";
import { Badge, Empty, t } from "@copilot/ui";
import { kindLabel, maskHint } from "./format";

export type TestResult = { ok: boolean; error: string; latencyMs: number | null };

export type StoreActions = {
  currentId: string;
  targetId: string;
  migrating: boolean;
  admin: boolean;
  manage: boolean;
  canTest: boolean;
  tests: Record<string, TestResult>;
  testing: ReadonlySet<string>;
  onEdit: (s: KnowledgeStore) => void;
  onTest: (s: KnowledgeStore) => void;
  onDelete: (s: KnowledgeStore) => void;
  onUse: (s: KnowledgeStore) => void;
  onDefault: (s: KnowledgeStore) => void;
};

function Line({ label, children }: { label: string; children: ReactNode }) {
  return <div className="flex min-w-0 gap-1.5"><span className="shrink-0 text-fg-subtle">{label}</span><span className="min-w-0 break-all mono">{children}</span></div>;
}

function StoreRow({ s, a }: { s: KnowledgeStore; a: StoreActions }) {
  const current = s.id === a.currentId;
  const target = a.migrating && s.id === a.targetId;
  const owns = s.scope === "instance" ? a.admin : a.manage;
  const test = a.tests[s.id];
  return (
    <li className="flex flex-col gap-2 border-t border-line/60 px-4 py-3 first:border-t-0 md:flex-row md:items-start md:justify-between">
      <div className="min-w-0 flex-1 space-y-1">
        <div className="flex flex-wrap items-center gap-1.5">
          <span className="font-medium break-words">{s.name}</span>
          <Badge>{kindLabel(s.kind)}</Badge>
          {s.isDefault && <Badge tone="violet">{t("Mặc định")}</Badge>}
          {current && <Badge tone="emerald">{t("Đang dùng")}</Badge>}
          {target && <Badge tone="sky">{t("Đang chuyển tới")}</Badge>}
        </div>
        <div className="space-y-0.5 text-xs text-fg-muted">
          <Line label="Endpoint">{s.endpoint || (s.kind === "builtin" ? t("DB chính") : "—")}</Line>
          {s.collection && <Line label={s.kind === "qdrant" ? "Collection" : "Schema"}>{s.collection}</Line>}
          {s.secretHint && <Line label={t("Bí mật")}>{maskHint(s.secretHint)}</Line>}
          <div>{t("{n} workspace đang dùng", { n: s.workspaces })}</div>
        </div>
        {test && (
          <div className={test.ok ? "text-xs text-success" : "text-xs text-danger break-words"}>
            {test.ok ? t("Kết nối được · {ms} ms", { ms: test.latencyMs ?? 0 }) : test.latencyMs === null ? test.error : t("Lỗi · {ms} ms · {error}", { ms: test.latencyMs, error: test.error })}
          </div>
        )}
      </div>
      <div className="flex flex-wrap gap-1.5 md:max-w-[50%] md:justify-end">
        {a.canTest && <button className="btn-ghost px-2 py-0.5 text-xs" disabled={a.testing.has(s.id)} onClick={() => a.onTest(s)}>{a.testing.has(s.id) ? t("Đang kiểm tra…") : t("Kiểm tra kết nối")}</button>}
        {a.manage && !current && !target && (
          <button className="btn-ghost px-2 py-0.5 text-xs" disabled={a.migrating} title={a.migrating ? t("Đang chuyển store, chờ xong rồi đổi tiếp.") : undefined} onClick={() => a.onUse(s)}>{t("Dùng cho workspace này")}</button>
        )}
        {a.admin && s.scope === "instance" && !s.isDefault && <button className="btn-ghost px-2 py-0.5 text-xs" onClick={() => a.onDefault(s)}>{t("Đặt mặc định")}</button>}
        {owns && s.kind !== "builtin" && <button className="btn-ghost px-2 py-0.5 text-xs" onClick={() => a.onEdit(s)}>{t("Sửa")}</button>}
        {owns && s.kind !== "builtin" && (
          <button className="btn-ghost px-2 py-0.5 text-xs text-danger" disabled={s.workspaces > 0 || current || target}
            title={s.workspaces > 0 || current || target ? t("Store đang được workspace dùng, không xoá được.") : undefined} onClick={() => a.onDelete(s)}>{t("Xoá")}</button>
        )}
      </div>
    </li>
  );
}

export function StoreGroup({ title, hint, stores, actions, empty }: { title: string; hint: string; stores: KnowledgeStore[]; actions: StoreActions; empty: string }) {
  return (
    <section className="card !p-0">
      <div className="border-b border-line px-4 py-3">
        <h2 className="text-sm font-semibold">{title} <span className="text-xs font-normal tabular-nums text-fg-subtle">{stores.length}</span></h2>
        <p className="mt-0.5 text-xs text-fg-muted">{hint}</p>
      </div>
      {stores.length === 0 ? <Empty>{empty}</Empty> : <ul>{stores.map((s) => <StoreRow key={s.id} s={s} a={actions} />)}</ul>}
    </section>
  );
}
