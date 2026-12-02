import { useEffect, useMemo, useState } from "react";
import { keepPreviousData, useQuery } from "@tanstack/react-query";
import { Crosshair, Search, X } from "lucide-react";
import { api, errorMessage } from "@copilot/client";
import { Card, cx, Empty, ErrorBox, Skeleton, t, useWorkspaceId } from "@copilot/ui";
import { colourOf, typeLabel } from "./colours";
import { GraphCanvas, type CanvasEdge, type CanvasNode } from "./GraphCanvas";

const limits = [100, 300, 1000];
const frame = "h-[clamp(560px,70vh,900px)]";

export function GraphTab() {
  const ws = useWorkspaceId();
  const [hidden, setHidden] = useState<Set<string>>(new Set());
  const [search, setSearch] = useState("");
  const [query, setQuery] = useState("");
  const [limit, setLimit] = useState(300);
  const [focus, setFocus] = useState("");
  const [selected, setSelected] = useState<string | null>(null);
  const [known, setKnown] = useState<{ type: string; count: number }[]>([]);

  useEffect(() => {
    const id = setTimeout(() => setQuery(search.trim()), 300);
    return () => clearTimeout(id);
  }, [search]);

  const visible = known.filter((x) => !hidden.has(x.type)).map((x) => x.type);
  const types = hidden.size === 0 ? [] : visible;
  const none = hidden.size > 0 && visible.length === 0;
  const q = useQuery({
    queryKey: ["kb-graph", ws, limit, types, query, focus],
    queryFn: () => api.knowledge.getGraph({ workspaceId: ws, limit, types, query, focus }),
    placeholderData: keepPreviousData,
    enabled: !none,
  });
  const data = q.data;

  useEffect(() => {
    if (!data) return;
    if (data.types.length > 0) setKnown(data.types.map((x) => ({ type: x.type, count: x.count })).sort((a, b) => b.count - a.count || a.type.localeCompare(b.type)));
    else if (hidden.size === 0) {
      const m = new Map<string, number>();
      for (const n of data.nodes) m.set(n.type, (m.get(n.type) ?? 0) + 1);
      setKnown([...m].map(([type, count]) => ({ type, count })).sort((a, b) => b.count - a.count || a.type.localeCompare(b.type)));
    }
  }, [data, hidden.size]);

  const nodes: CanvasNode[] = useMemo(() => {
    if (none || !data) return [];
    if (!focus || hidden.size === 0) return data.nodes;
    return data.nodes.filter((n) => n.key === focus || !hidden.has(n.type));
  }, [data, none, focus, hidden]);
  const edges: CanvasEdge[] = useMemo(() => {
    if (none || !data) return [];
    if (nodes.length === data.nodes.length) return data.edges;
    const keep = new Set(nodes.map((n) => n.key));
    return data.edges.filter((e) => keep.has(e.from) && keep.has(e.to));
  }, [data, none, nodes]);
  const byKey = useMemo(() => new Map(nodes.map((n) => [n.key, n])), [nodes]);
  const current = selected ? byKey.get(selected) : undefined;
  const focusNode = focus ? byKey.get(focus) : undefined;
  const filtered = hidden.size > 0 || query !== "" || focus !== "";

  const toggle = (type: string) => setHidden((h) => {
    const next = new Set(h);
    if (next.has(type)) next.delete(type); else next.add(type);
    return next;
  });

  return (
    <Card title={t("Đồ thị tri thức ({e} thực thể, {r} quan hệ)", { e: data?.entities ?? 0, r: data?.relations ?? 0 })}>
      <div className="mb-3 flex flex-wrap items-center gap-2">
        <div className="relative w-full sm:w-56">
          <Search size={14} className="absolute left-2.5 top-2 text-fg-subtle" />
          <input className="input h-8 py-0 pl-8 text-sm" placeholder={t("Tìm theo tên thực thể…")} value={search} onChange={(e) => setSearch(e.target.value)} />
        </div>
        <label className="flex items-center gap-1.5 text-xs text-fg-muted">
          {t("Số node")}
          <select className="input h-8 w-auto py-0 text-sm" value={limit} onChange={(e) => setLimit(Number(e.target.value))}>
            {limits.map((n) => <option key={n} value={n}>{n}</option>)}
          </select>
        </label>
        {focus && (
          <button type="button" className="btn-ghost h-8 max-w-full py-0 text-xs" onClick={() => setFocus("")} title={t("Bỏ tập trung")}>
            <Crosshair size={13} /><span className="truncate">{t("Tập trung: {name}", { name: focusNode?.name ?? focus })}</span><X size={13} />
          </button>
        )}
        {data?.truncated && <span className="text-xs text-fg-muted">{t("Đang hiện {n}/{m} thực thể", { n: data.nodes.length, m: data.entities })}</span>}
        {q.isFetching && !q.isLoading && <span className="text-xs text-fg-subtle">{t("Đang tải…")}</span>}
      </div>
      {known.length > 0 && (
        <div className="mb-3 flex flex-wrap gap-1.5">
          {known.map((x) => {
            const on = !hidden.has(x.type);
            return (
              <button
                key={x.type}
                type="button"
                aria-pressed={on}
                onClick={() => toggle(x.type)}
                className={cx("inline-flex items-center gap-1.5 rounded-full border px-2.5 py-0.5 text-xs transition", on ? "border-line bg-surface text-fg" : "border-dashed border-line bg-transparent text-fg-subtle line-through")}
              >
                <span className="h-2 w-2 shrink-0 rounded-full" style={{ background: colourOf(x.type), opacity: on ? 1 : 0.35 }} />
                {typeLabel(x.type)}
                <span className="tabular-nums text-fg-subtle">{x.count}</span>
              </button>
            );
          })}
        </div>
      )}
      <ErrorBox error={q.error ? errorMessage(q.error) : null} />
      <div className="flex flex-col gap-3 lg:flex-row">
        <div className={cx("w-full min-w-0 lg:flex-1", frame)}>
          {q.isLoading ? <Skeleton rows={6} />
            : nodes.length === 0 ? (
              <div className="flex h-full items-center justify-center rounded-md border border-line bg-surface-2">
                <Empty>{none ? t("Chưa chọn loại thực thể nào.") : filtered ? t("Không có thực thể khớp bộ lọc.") : t("Chưa có thực thể — nạp tài liệu để mô hình rút thực thể và quan hệ.")}</Empty>
              </div>
            )
            : <GraphCanvas nodes={nodes} edges={edges} selected={current ? current.key : null} onSelect={setSelected} />}
        </div>
        {current && (
          <aside className="flex min-w-0 flex-col rounded-md border border-line bg-surface p-3 lg:w-80 lg:shrink-0 lg:max-h-[clamp(560px,70vh,900px)]">
            <div className="mb-2 flex items-start gap-2">
              <span className="mt-1.5 h-2.5 w-2.5 shrink-0 rounded-full" style={{ background: colourOf(current.type) }} />
              <div className="min-w-0 flex-1">
                <div className="break-words text-sm font-semibold">{current.name}</div>
                <div className="text-xs text-fg-muted">{typeLabel(current.type)} · {t("{n} quan hệ", { n: current.degree })}</div>
              </div>
              <button type="button" className="btn-ghost h-7 w-7 !px-0" title={t("Đóng")} aria-label={t("Đóng")} onClick={() => setSelected(null)}><X size={14} /></button>
            </div>
            <div className="mb-3 flex flex-wrap gap-2">
              {focus !== current.key && <button type="button" className="btn-primary py-1 text-xs" onClick={() => setFocus(current.key)}><Crosshair size={13} />{t("Mở rộng quanh đây")}</button>}
              {focus && <button type="button" className="btn-ghost py-1 text-xs" onClick={() => setFocus("")}>{t("Bỏ tập trung")}</button>}
            </div>
            <Relations nodeKey={current.key} edges={edges} byKey={byKey} onPick={setSelected} />
          </aside>
        )}
      </div>
      <p className="mt-2 text-xs text-fg-subtle">{t("Lăn chuột để phóng to, kéo nền để di chuyển, bấm một thực thể để xem quan hệ. Kích thước theo số quan hệ, màu theo loại.")}</p>
    </Card>
  );
}

function Relations({ nodeKey, edges, byKey, onPick }: { nodeKey: string; edges: CanvasEdge[]; byKey: Map<string, CanvasNode>; onPick: (key: string) => void }) {
  const rows = useMemo(() => edges
    .filter((e) => e.from === nodeKey || e.to === nodeKey)
    .map((e) => {
      const out = e.from === nodeKey, other = out ? e.to : e.from;
      return { out, type: e.type, other, name: byKey.get(other)?.name ?? other, colour: colourOf(byKey.get(other)?.type ?? "") };
    })
    .sort((a, b) => Number(b.out) - Number(a.out) || a.type.localeCompare(b.type) || a.name.localeCompare(b.name)), [nodeKey, edges, byKey]);
  return (
    <div className="flex min-h-0 flex-1 flex-col">
      <div className="mb-1 text-xs font-medium text-fg-muted">{t("Quan hệ trong khung ({n})", { n: rows.length })}</div>
      {rows.length === 0 ? <div className="text-xs text-fg-subtle">{t("Không có quan hệ với các thực thể đang hiện.")}</div> : (
        <ul className="min-h-0 max-h-80 space-y-1 overflow-auto text-sm lg:max-h-none lg:flex-1">
          {rows.map((r, i) => (
            <li key={i}>
              <button type="button" className="flex w-full min-w-0 items-center gap-1.5 rounded px-1 py-0.5 text-left hover:bg-surface-2" onClick={() => onPick(r.other)}>
                <span className="shrink-0 text-xs text-fg-subtle">{r.out ? "→" : "←"}</span>
                <span className="shrink-0 text-xs text-fg-muted">{r.type}</span>
                <span className="h-2 w-2 shrink-0 rounded-full" style={{ background: r.colour }} />
                <span className="truncate">{r.name}</span>
              </button>
            </li>
          ))}
        </ul>
      )}
    </div>
  );
}
