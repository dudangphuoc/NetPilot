import { Plus } from "lucide-react";
import type { ContextPack } from "@copilot/client";
import { Badge, Empty, locale, RelTime, t } from "@copilot/ui";

function PackRow({ p, onOpen, onEdit, onDelete }: { p: ContextPack; onOpen: () => void; onEdit: () => void; onDelete: () => void }) {
  return (
    <li className="flex flex-col gap-2 border-t border-line/60 px-4 py-3 first:border-t-0 md:flex-row md:items-start md:justify-between">
      <button className="min-w-0 flex-1 space-y-1 text-left" onClick={onOpen}>
        <div className="flex flex-wrap items-center gap-1.5">
          <span className="font-medium break-words">{p.title || p.name}</span>
          <span className="mono text-xs text-fg-subtle break-all">{p.name}</span>
          {p.autoInject && <Badge tone="sky">{t("Tự nạp")}</Badge>}
          {p.mcpServer && <Badge tone="violet">MCP · {p.mcpServer}</Badge>}
          {p.connectors > 0 && <Badge>{t("{n} connector", { n: p.connectors })}</Badge>}
        </div>
        {p.description && <div className="text-xs text-fg-muted break-words">{p.description}</div>}
        <div className="flex flex-wrap gap-x-3 text-xs text-fg-muted">
          <span className="tabular-nums">{t("{n} item", { n: p.items.toLocaleString(locale()) })}</span>
          {p.staleItems > 0 && <span className="tabular-nums text-warning">{t("{n} lâu không dùng", { n: p.staleItems.toLocaleString(locale()) })}</span>}
          <span>{t("Cập nhật")} <RelTime at={p.updatedAt} /></span>
        </div>
      </button>
      <div className="flex flex-wrap gap-1.5 md:justify-end">
        <button className="btn-ghost px-2 py-0.5 text-xs" onClick={onOpen}>{t("Mở")}</button>
        {p.editable && <button className="btn-ghost px-2 py-0.5 text-xs" onClick={onEdit}>{t("Sửa")}</button>}
        {p.editable && <button className="btn-ghost px-2 py-0.5 text-xs text-danger" onClick={onDelete}>{t("Xoá")}</button>}
      </div>
    </li>
  );
}

export function ContextPackList({ title, hint, packs, canCreate, onCreate, onOpen, onEdit, onDelete }: {
  title: string; hint: string; packs: ContextPack[]; canCreate: boolean; onCreate: () => void;
  onOpen: (p: ContextPack) => void; onEdit: (p: ContextPack) => void; onDelete: (p: ContextPack) => void;
}) {
  return (
    <section className="card !p-0">
      <div className="flex flex-wrap items-start justify-between gap-2 border-b border-line px-4 py-3">
        <div className="min-w-0 flex-1">
          <h2 className="text-sm font-semibold">{title} <span className="text-xs font-normal tabular-nums text-fg-subtle">{packs.length}</span></h2>
          <p className="text-xs text-fg-muted">{hint}</p>
        </div>
        {canCreate && <button className="btn-ghost px-2 py-1 text-xs" onClick={onCreate}><Plus size={14} /> {t("Thêm pack")}</button>}
      </div>
      {packs.length === 0 ? <Empty>{t("Chưa có pack nào.")}</Empty> : (
        <ul>{packs.map((p) => <PackRow key={p.id} p={p} onOpen={() => onOpen(p)} onEdit={() => onEdit(p)} onDelete={() => onDelete(p)} />)}</ul>
      )}
    </section>
  );
}
