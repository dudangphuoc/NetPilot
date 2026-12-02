import { useEffect, useState } from "react";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { Plus } from "lucide-react";
import { api, errorMessage, type KnowledgeConnector } from "@copilot/client";
import { ConfirmDialog, ErrorBox, Skeleton, t, useCan, useSession, useWorkspaceId } from "@copilot/ui";
import { ConnectorForm } from "./ConnectorForm";
import { draftOf, fallbackZone, type ConnectorScope, type ConnectorTest } from "./ConnectorFormat";
import { ConnectorList, type ConnectorActions } from "./ConnectorList";
import { ConnectorPushHelp } from "./ConnectorPushHelp";
import { ConnectorRuns } from "./ConnectorRuns";

type Requested = Record<string, { lastRunId: string; at: number }>;

const pendingMs = 60_000;

export function ConnectorTab() {
  const ws = useWorkspaceId();
  const { me } = useSession();
  const can = useCan();
  const queries = useQueryClient();
  const scopes: ConnectorScope[] = [
    ...(can("knowledge.manage") ? ["workspace" as const] : []),
    ...(can("workspace.read") ? ["private" as const] : []),
    ...(me.isInstanceAdmin ? ["instance" as const] : []),
  ];
  const [requested, setRequested] = useState<Requested>({});
  const list = useQuery({
    queryKey: ["kb-connectors", ws],
    queryFn: () => api.knowledge.listConnectors({ workspaceId: ws }),
    refetchInterval: (q) => (q.state.data?.connectors.some((c) => c.running) || Object.keys(requested).length > 0 ? 3000 : false),
  });
  const connectors = list.data?.connectors ?? [];
  useEffect(() => {
    if (!list.data) return;
    setRequested((cur) => {
      const now = Date.now();
      const next: Requested = {};
      for (const [id, r] of Object.entries(cur)) {
        const c = list.data.connectors.find((x) => x.id === id);
        if (c && !c.running && (c.lastRun?.id ?? "") === r.lastRunId && now - r.at < pendingMs) next[id] = r;
      }
      return Object.keys(next).length === Object.keys(cur).length ? cur : next;
    });
  }, [list.data, list.dataUpdatedAt]);
  const [editing, setEditing] = useState<KnowledgeConnector | "new" | null>(null);
  const [history, setHistory] = useState<KnowledgeConnector | null>(null);
  const [help, setHelp] = useState<KnowledgeConnector | null>(null);
  const [removing, setRemoving] = useState<KnowledgeConnector | null>(null);
  const [keepSources, setKeepSources] = useState(false);
  const [tests, setTests] = useState<Record<string, ConnectorTest>>({});
  const [testing, setTesting] = useState<ReadonlySet<string>>(new Set());
  const forget = (id: string) => setTests(({ [id]: _, ...rest }) => rest);
  const refresh = () => {
    void queries.invalidateQueries({ queryKey: ["kb-connectors", ws] });
    void queries.invalidateQueries({ queryKey: ["kb-connector-runs", ws] });
  };
  const run = useMutation({
    mutationFn: (c: KnowledgeConnector) => api.knowledge.runConnector({ workspaceId: c.workspaceId || ws, id: c.id }),
    onSuccess: (_, c) => {
      setRequested((cur) => ({ ...cur, [c.id]: { lastRunId: c.lastRun?.id ?? "", at: Date.now() } }));
      refresh();
    },
  });
  const test = async (c: KnowledgeConnector) => {
    setTesting((x) => new Set(x).add(c.id));
    let result: ConnectorTest;
    try {
      const r = await api.knowledge.testConnector({ connector: draftOf(c), scheduleOnly: false });
      result = { ok: r.ok, message: r.message, sample: r.sample };
    } catch (e) {
      result = { ok: false, message: errorMessage(e), sample: [] };
    }
    setTests((x) => ({ ...x, [c.id]: result }));
    setTesting((x) => { const next = new Set(x); next.delete(c.id); return next; });
  };
  const remove = useMutation({
    mutationFn: ({ c, keep }: { c: KnowledgeConnector; keep: boolean }) => api.knowledge.deleteConnector({ workspaceId: c.workspaceId || ws, id: c.id, keepSources: keep }),
    onSuccess: (_, { c }) => {
      setRemoving(null);
      forget(c.id);
      refresh();
      void queries.invalidateQueries({ queryKey: ["kb"] });
    },
  });
  const actions: ConnectorActions = {
    tests, testing, requested: new Set(Object.keys(requested)),
    onRun: (c) => run.mutate(c), onTest: (c) => void test(c), onEdit: setEditing, onRuns: setHistory, onPush: setHelp,
    onDelete: (c) => { setKeepSources(false); remove.reset(); setRemoving(c); },
  };
  const err = [list.error, run.error].find(Boolean);
  return (
    <div className="space-y-4">
      <ErrorBox error={err ? errorMessage(err) : null} />
      <div className="flex flex-wrap items-center justify-between gap-2">
        <p className="min-w-0 flex-1 text-xs text-fg-muted">{t("Connector tự đồng bộ tài liệu từ S3/MinIO, Git, trang web hoặc nhận tài liệu đẩy qua API. Tài liệu không đổi được bỏ qua; tài liệu biến mất ở nguồn bị xoá theo.")}</p>
        {scopes.length > 0 && <button className="btn-primary" onClick={() => setEditing("new")}><Plus size={14} /> {t("Thêm connector")}</button>}
      </div>
      {list.isLoading ? <div className="card"><Skeleton /></div> : (
        <ConnectorList connectors={connectors} actions={actions} empty={t("Chưa có connector nào.")} />
      )}
      {editing && (
        <ConnectorForm connector={editing === "new" ? null : editing} scopes={scopes} defaultZone={me.timezone || fallbackZone} onClose={() => setEditing(null)}
          onSaved={(c, created) => {
            if (c) forget(c.id);
            setEditing(null);
            refresh();
            if (created && c?.kind === "push") setHelp(c);
          }} />
      )}
      {history && <ConnectorRuns connector={history} onClose={() => setHistory(null)} />}
      {help && <ConnectorPushHelp connector={help} onClose={() => setHelp(null)} />}
      {removing && (
        <ConfirmDialog title={t("Xoá connector {name}?", { name: removing.name })} action={t("Xoá connector")} busy={remove.isPending}
          onClose={() => { setRemoving(null); remove.reset(); }} onConfirm={() => remove.mutate({ c: removing, keep: keepSources })}>
          <div className="space-y-2">
            <ErrorBox error={remove.error ? errorMessage(remove.error) : null} />
            <p>{removing.target === "context"
              ? (keepSources
                ? t("Connector bị xoá; {n} item được giữ trong pack, tách khỏi connector và không còn tự đồng bộ.", { n: removing.documents })
                : t("Connector và {n} item của nó trong pack bị xoá (dọn dần ở nền). Thao tác này không hoàn tác được.", { n: removing.documents }))
              : keepSources
              ? t("Connector bị xoá; {n} tài liệu được giữ lại thành nguồn thường và không còn tự đồng bộ.", { n: removing.documents })
              : t("Connector và {n} tài liệu của nó bị xoá (dọn dần ở nền). Thao tác này không hoàn tác được.", { n: removing.documents })}</p>
            <label className="flex items-center gap-2 text-sm text-fg">
              <input type="checkbox" checked={keepSources} onChange={(e) => setKeepSources(e.target.checked)} />
              {removing.target === "context" ? t("Giữ item trong pack (tách khỏi connector)") : t("Giữ tài liệu thành nguồn thường")}
            </label>
          </div>
        </ConfirmDialog>
      )}
    </div>
  );
}
