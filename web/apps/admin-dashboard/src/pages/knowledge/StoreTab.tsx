import { useState } from "react";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { Plus } from "lucide-react";
import { api, errorMessage, type KnowledgeStore } from "@copilot/client";
import { ConfirmDialog, ErrorBox, Skeleton, t, useCan, useSession, useWorkspaceId } from "@copilot/ui";
import { QuotaCard } from "./QuotaCard";
import { StoreForm } from "./StoreForm";
import { StoreGroup, type StoreActions, type TestResult } from "./StoreList";
import { StoreStatusCard } from "./StoreStatusCard";

export function StoreTab() {
  const ws = useWorkspaceId();
  const { me } = useSession();
  const can = useCan();
  const admin = me.isInstanceAdmin;
  const manage = can("workspace.manage");
  const queries = useQueryClient();
  const status = useQuery({
    queryKey: ["kb-store", ws],
    queryFn: () => api.knowledge.getWorkspaceStore({ workspaceId: ws }),
    refetchInterval: (q) => (q.state.data?.status?.state === "migrating" ? 2000 : false),
  });
  const migrating = status.data?.status?.state === "migrating";
  const list = useQuery({ queryKey: ["kb-stores", ws], queryFn: () => api.knowledge.listStores({ workspaceId: ws }), refetchInterval: migrating ? 2000 : false });
  const [editing, setEditing] = useState<KnowledgeStore | "new" | null>(null);
  const [moving, setMoving] = useState<KnowledgeStore | null>(null);
  const [removing, setRemoving] = useState<KnowledgeStore | null>(null);
  const [tests, setTests] = useState<Record<string, TestResult>>({});
  const [testing, setTesting] = useState<ReadonlySet<string>>(new Set());
  const refresh = () => {
    void queries.invalidateQueries({ queryKey: ["kb-store"] });
    void queries.invalidateQueries({ queryKey: ["kb-stores"] });
  };
  const forget = (id: string) => setTests(({ [id]: _, ...rest }) => rest);
  const move = useMutation({
    mutationFn: (storeId: string) => api.knowledge.setWorkspaceStore({ workspaceId: ws, storeId }),
    onSuccess: () => { setMoving(null); refresh(); },
  });
  const test = async (s: KnowledgeStore) => {
    setTesting((x) => new Set(x).add(s.id));
    let result: TestResult;
    try {
      const r = await api.knowledge.testStore({ workspaceId: ws, id: s.id });
      result = { ok: r.ok, error: r.error, latencyMs: r.latencyMs };
    } catch (e) {
      result = { ok: false, error: errorMessage(e), latencyMs: null };
    }
    setTests((x) => ({ ...x, [s.id]: result }));
    setTesting((x) => { const next = new Set(x); next.delete(s.id); return next; });
  };
  const remove = useMutation({
    mutationFn: (s: KnowledgeStore) => api.knowledge.deleteStore({ workspaceId: s.scope === "workspace" ? s.workspaceId : "", id: s.id }),
    onSuccess: (_, s) => { setRemoving(null); forget(s.id); refresh(); },
  });
  const makeDefault = useMutation({
    mutationFn: (s: KnowledgeStore) => api.knowledge.saveStore({
      workspaceId: "", id: s.id, name: s.name, kind: s.kind, endpoint: s.endpoint, collection: s.collection, secret: "", isDefault: true,
    }),
    onSuccess: refresh,
  });
  const stores = list.data?.stores ?? [];
  const current = status.data?.status?.storeId || stores.find((s) => s.scope === "instance" && s.isDefault)?.id || "";
  const actions: StoreActions = {
    currentId: current, targetId: status.data?.status?.targetStoreId ?? "", migrating, admin, manage, canTest: can("knowledge.manage"),
    tests, testing,
    onEdit: setEditing, onTest: (s) => void test(s), onDelete: setRemoving, onUse: setMoving, onDefault: (s) => makeDefault.mutate(s),
  };
  const err = [status.error, list.error, makeDefault.error, move.isPending || moving ? null : move.error].find(Boolean);
  return (
    <div className="space-y-4">
      <ErrorBox error={err ? errorMessage(err) : null} />
      {status.isLoading ? <div className="card"><Skeleton /></div> : (
        <div className="grid gap-4 lg:grid-cols-2">
          <StoreStatusCard status={status.data?.status} fallbackName={stores.find((s) => s.id === current)?.name ?? ""} canMove={manage}
            retrying={move.isPending} onRetry={(id) => move.mutate(id)} />
          <QuotaCard data={status.data} admin={admin} />
        </div>
      )}
      {manage && (
        <div className="flex flex-wrap items-center justify-between gap-2">
          <p className="min-w-0 flex-1 text-xs text-fg-muted">{t("Đổi store thì dữ liệu được chuyển từ gói chunk đã lưu, không nhúng lại; đồ thị vẫn ở DB chính.")}</p>
          <button className="btn-primary" onClick={() => setEditing("new")}><Plus size={14} /> {admin ? t("Thêm store") : t("Thêm store riêng")}</button>
        </div>
      )}
      {list.isLoading ? <div className="card"><Skeleton /></div> : (
        <>
          <StoreGroup title={t("Dùng chung")} hint={t("Do quản trị hệ thống khai báo; mọi workspace chọn được.")} stores={stores.filter((s) => s.scope === "instance")}
            actions={actions} empty={t("Chưa có store dùng chung.")} />
          <StoreGroup title={t("Của workspace này")} hint={t("Hạ tầng riêng của workspace (Qdrant hoặc Postgres ngoài); chỉ workspace này dùng được.")}
            stores={stores.filter((s) => s.scope !== "instance")} actions={actions} empty={t("Chưa có store riêng.")} />
        </>
      )}
      {editing && (
        <StoreForm store={editing === "new" ? null : editing} admin={admin} manage={manage} onClose={() => setEditing(null)}
          onSaved={(id) => { forget(id); setEditing(null); refresh(); }} />
      )}
      {moving && (
        <ConfirmDialog title={t("Dùng {name} cho workspace này?", { name: moving.name })} action={t("Chuyển store")} busy={move.isPending}
          onClose={() => { setMoving(null); move.reset(); }} onConfirm={() => move.mutate(moving.id)}>
          <div className="space-y-2">
            <ErrorBox error={move.error ? errorMessage(move.error) : null} />
            <p>{t("Toàn bộ vector của workspace sẽ được chuyển sang {name} từ gói chunk đã lưu, không nhúng lại. Tìm kiếm vẫn dùng store cũ cho tới khi chuyển xong; sau đó dữ liệu ở store cũ bị xoá.", { name: moving.name })}</p>
          </div>
        </ConfirmDialog>
      )}
      {removing && (
        <ConfirmDialog title={t("Xoá store {name}?", { name: removing.name })} action={t("Xoá store")} busy={remove.isPending}
          onClose={() => { setRemoving(null); remove.reset(); }} onConfirm={() => remove.mutate(removing)}>
          <div className="space-y-2">
            <ErrorBox error={remove.error ? errorMessage(remove.error) : null} />
            <p>{t("Chỉ xoá được store không còn workspace nào dùng. Thao tác này không hoàn tác được.")}</p>
          </div>
        </ConfirmDialog>
      )}
    </div>
  );
}
