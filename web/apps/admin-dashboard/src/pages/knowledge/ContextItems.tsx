import { useState } from "react";
import { useInfiniteQuery, useMutation, useQueryClient } from "@tanstack/react-query";
import { ArrowLeft, Plus, Search } from "lucide-react";
import { api, errorMessage, type ContextItem, type ContextPack } from "@copilot/client";
import { Badge, Card, ConfirmDialog, Empty, ErrorBox, RelTime, Skeleton, StatusBadge, t } from "@copilot/ui";
import { contextKinds, embedTone, layerLabel } from "./ContextFormat";
import { ContextItemEditor } from "./ContextItemEditor";

export function ContextItems({ pack, onBack }: { pack: ContextPack; onBack: () => void }) {
  const queries = useQueryClient();
  const [kind, setKind] = useState("");
  const [search, setSearch] = useState("");
  const [editing, setEditing] = useState<string | "new" | null>(null);
  const [removing, setRemoving] = useState<ContextItem | null>(null);
  const q = search.trim();
  const list = useInfiniteQuery({
    queryKey: ["context-items", pack.id, kind, q],
    initialPageParam: "",
    queryFn: ({ pageParam }) => api.context.listContextItems({ packId: pack.id, kind, query: q, after: pageParam, limit: 100 }),
    getNextPageParam: (last) => last.next || null,
    refetchInterval: (x) => (x.state.data?.pages.some((p) => p.items.some((i) => i.embedStatus === "queued" || i.embedStatus === "processing")) ? 3000 : false),
  });
  const refresh = () => {
    void queries.invalidateQueries({ queryKey: ["context-items", pack.id] });
    void queries.invalidateQueries({ queryKey: ["context-packs"] });
  };
  const remove = useMutation({
    mutationFn: (i: ContextItem) => api.context.deleteContextItem({ id: i.id }),
    onSuccess: () => { setRemoving(null); refresh(); },
  });
  const rows = list.data?.pages.flatMap((p) => p.items) ?? [];
  return (
    <div className="space-y-3">
      <div className="flex flex-wrap items-center gap-2">
        <button className="btn-ghost px-2" onClick={onBack} aria-label={t("Quay lại danh sách pack")}><ArrowLeft size={16} /></button>
        <div className="min-w-0 flex-1">
          <div className="flex flex-wrap items-center gap-1.5">
            <h2 className="font-semibold break-words">{pack.title || pack.name}</h2>
            <Badge tone={pack.layer === "shared" ? "violet" : pack.layer === "personal" ? "amber" : "slate"}>{layerLabel(pack.layer)}</Badge>
            {pack.mcpServer && <Badge tone="violet">MCP · {pack.mcpServer}</Badge>}
          </div>
          <div className="mono text-xs text-fg-subtle break-all">{`context://${pack.layer}/${pack.name}/`}</div>
        </div>
        {pack.editable && <button className="btn-primary" onClick={() => setEditing("new")}><Plus size={14} /> {t("Thêm item")}</button>}
      </div>
      <div className="flex flex-wrap items-center gap-2">
        <select className="input h-8 w-auto py-0 text-sm" value={kind} onChange={(e) => setKind(e.target.value)} aria-label={t("Loại")}>
          <option value="">{t("Mọi loại")}</option>
          {contextKinds.map((k) => <option key={k} value={k}>{k}</option>)}
        </select>
        <div className="relative min-w-0 flex-1 sm:max-w-72">
          <Search size={14} className="absolute left-2.5 top-2 text-fg-subtle" />
          <input className="input h-8 py-0 pl-8 text-sm" placeholder={t("Tìm theo đường dẫn hoặc tiêu đề…")} value={search} onChange={(e) => setSearch(e.target.value)} />
        </div>
      </div>
      <ErrorBox error={list.error ? errorMessage(list.error) : remove.error ? errorMessage(remove.error) : null} />
      <Card className="!p-0">
        {list.isLoading ? <div className="p-4"><Skeleton /></div> : rows.length === 0 ? <Empty>{q || kind ? t("Không có item khớp.") : t("Pack chưa có item nào.")}</Empty> : (
          <table className="w-full table-fixed text-sm">
            <thead className="border-b border-line text-left text-[11px] uppercase tracking-wide text-fg-subtle"><tr>
              <th className="px-4 py-2 font-medium">{t("Item")}</th>
              <th className="hidden w-20 font-medium md:table-cell">{t("Loại")}</th>
              <th className="hidden w-16 text-right font-medium sm:table-cell">Token</th>
              <th className="w-28 font-medium">{t("Nhúng")}</th>
              <th className="hidden w-28 text-right font-medium lg:table-cell">{t("Cập nhật")}</th>
              {pack.editable && <th className="w-16 px-4" />}
            </tr></thead>
            <tbody>{rows.map((i) => (
              <tr key={i.id} className="cursor-pointer border-t border-line/60 align-top hover:bg-surface-2" onClick={() => setEditing(i.id)}>
                <td className="px-4 py-2">
                  <div className="flex flex-wrap items-center gap-1.5">
                    <span className="font-medium break-words">{i.title}</span>
                    <span className="md:hidden"><Badge>{i.kind}</Badge></span>
                    {i.stale && <Badge tone="amber">{t("Lâu không dùng")}</Badge>}
                    {i.connectorId && <Badge>{t("Connector")}</Badge>}
                  </div>
                  <div className="mono text-xs text-fg-subtle break-all">{i.path}</div>
                  <div className="line-clamp-2 text-xs text-fg-muted break-words">{i.summary}</div>
                </td>
                <td className="hidden py-2 md:table-cell"><Badge>{i.kind}</Badge></td>
                <td className="hidden py-2 text-right tabular-nums sm:table-cell">{i.summaryTokens}</td>
                <td className="py-2"><StatusBadge status={embedTone[i.embedStatus] ?? i.embedStatus} />{i.embedError && <div className="text-xs text-danger break-words">{i.embedError}</div>}</td>
                <td className="hidden py-2 text-right text-xs text-fg-muted lg:table-cell"><RelTime at={i.updatedAt} /></td>
                {pack.editable && (
                  <td className="px-4 py-2 text-right" onClick={(e) => e.stopPropagation()}>
                    <button className="btn-ghost px-2 py-0.5 text-xs text-danger" onClick={() => { remove.reset(); setRemoving(i); }}>{t("Xoá")}</button>
                  </td>
                )}
              </tr>
            ))}</tbody>
          </table>
        )}
        {list.hasNextPage && <div className="border-t border-line p-2 text-center"><button className="btn-ghost text-sm" disabled={list.isFetchingNextPage} onClick={() => void list.fetchNextPage()}>{t("Tải thêm")}</button></div>}
      </Card>
      {editing && <ContextItemEditor pack={pack} id={editing === "new" ? null : editing} onClose={() => setEditing(null)} onSaved={refresh} />}
      {removing && (
        <ConfirmDialog title={t("Xoá item {path}?", { path: removing.path })} action={t("Xoá item")} busy={remove.isPending}
          onClose={() => { setRemoving(null); remove.reset(); }} onConfirm={() => remove.mutate(removing)}>
          <p>{removing.connectorId ? t("Item do connector đồng bộ sẽ được thêm lại ở lần đồng bộ sau nếu nguồn còn tệp này.") : t("Item và các phiên bản cũ không còn đọc được.")}</p>
        </ConfirmDialog>
      )}
    </div>
  );
}
