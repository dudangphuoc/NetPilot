import { useState } from "react";
import { useMutation } from "@tanstack/react-query";
import { api, errorMessage, type KnowledgeStore } from "@copilot/client";
import { ErrorBox, Field, Sheet, t, useWorkspaceId } from "@copilot/ui";
import { kindLabel, maskHint } from "./format";

type Scope = "instance" | "workspace";

export function StoreForm({ store, admin, manage, onClose, onSaved }: {
  store: KnowledgeStore | null; admin: boolean; manage: boolean; onClose: () => void; onSaved: (id: string) => void;
}) {
  const ws = useWorkspaceId();
  const editing = store !== null;
  const [scope, setScope] = useState<Scope>(store ? (store.scope === "instance" ? "instance" : "workspace") : manage ? "workspace" : "instance");
  const [kind, setKind] = useState(store?.kind ?? "qdrant");
  const [name, setName] = useState(store?.name ?? "");
  const [endpoint, setEndpoint] = useState(store?.endpoint ?? "");
  const [collection, setCollection] = useState(store?.collection ?? "");
  const [secret, setSecret] = useState("");
  const [isDefault, setIsDefault] = useState(store?.isDefault ?? false);
  const save = useMutation({
    mutationFn: () => api.knowledge.saveStore({
      workspaceId: scope === "workspace" ? (store?.workspaceId || ws) : "", id: store?.id ?? "", name: name.trim(), kind,
      endpoint: kind === "qdrant" ? endpoint.trim() : store?.endpoint ?? "", collection: collection.trim(), secret, isDefault: scope === "instance" && isDefault,
    }),
    onSuccess: (r) => onSaved(r.store?.id ?? store?.id ?? ""),
  });
  const qdrant = kind === "qdrant";
  const valid = name.trim() !== "" && (qdrant ? endpoint.trim() !== "" : editing || secret !== "");
  const keep = editing ? (store.secretHint ? t("Để trống = giữ bí mật hiện tại ({hint})", { hint: maskHint(store.secretHint) }) : t("Để trống = giữ bí mật hiện tại")) : "";
  const hint = editing ? maskHint(store.secretHint) : "";
  return (
    <Sheet title={editing ? t("Sửa store {name}", { name: store.name }) : t("Thêm store vector")} onClose={onClose}
      footer={<>
        <button className="btn-ghost" onClick={onClose}>{t("Huỷ")}</button>
        <button className="btn-primary" disabled={!valid || save.isPending} onClick={() => save.mutate()}>{save.isPending ? t("Đang lưu…") : t("Lưu")}</button>
      </>}>
      <div className="space-y-3">
        <ErrorBox error={save.error ? errorMessage(save.error) : null} />
        <Field label={t("Phạm vi")}>
          <select className="input" value={scope} disabled={editing || !admin || !manage} onChange={(e) => setScope(e.target.value as Scope)}>
            {(manage || scope === "workspace") && <option value="workspace">{t("Của workspace này")}</option>}
            {(admin || scope === "instance") && <option value="instance">{t("Dùng chung (mọi workspace)")}</option>}
          </select>
        </Field>
        <Field label={t("Loại")}>
          <select className="input" value={kind} disabled={editing} onChange={(e) => { setKind(e.target.value); setSecret(""); setEndpoint(""); setCollection(""); }}>
            {editing && kind === "builtin" && <option value="builtin">{kindLabel("builtin")}</option>}
            <option value="qdrant">{kindLabel("qdrant")}</option>
            <option value="pgvector">{kindLabel("pgvector")}</option>
          </select>
        </Field>
        <Field label={t("Tên")}><input className="input" value={name} onChange={(e) => setName(e.target.value)} /></Field>
        {qdrant && (
          <>
            <Field label={t("URL gRPC")}><input className="input mono" placeholder="https://qdrant.example.com:6334" value={endpoint} onChange={(e) => setEndpoint(e.target.value)} /></Field>
            <Field label="API key"><input className="input mono" type="password" autoComplete="new-password" placeholder={hint} value={secret} onChange={(e) => setSecret(e.target.value)} /></Field>
            {keep && <p className="-mt-2 text-xs text-fg-muted">{keep}</p>}
            <Field label="Collection"><input className="input mono" placeholder="copilot_knowledge" value={collection} onChange={(e) => setCollection(e.target.value)} /></Field>
          </>
        )}
        {kind === "pgvector" && (
          <>
            <Field label="Connection string"><input className="input mono" type="password" autoComplete="new-password"
              placeholder={hint || "Host=db.example.com;Port=5432;Database=vectors;Username=copilot;Password=…"} value={secret} onChange={(e) => setSecret(e.target.value)} /></Field>
            {keep && <p className="-mt-2 text-xs text-fg-muted">{keep}</p>}
            <Field label="Schema"><input className="input mono" placeholder="copilot_knowledge" value={collection} onChange={(e) => setCollection(e.target.value)} /></Field>
            {editing && store.endpoint && <p className="text-xs text-fg-muted">{t("Máy chủ hiện tại: {host}", { host: store.endpoint })}</p>}
          </>
        )}
        <p className="text-xs text-fg-muted">{t("Bí mật được niêm phong ở server và không bao giờ hiện lại, chỉ hiện 4 ký tự cuối.")}</p>
        {scope === "workspace" && <p className="text-xs text-fg-muted">{t("Store của workspace không được trỏ tới địa chỉ nội bộ (loopback, mạng riêng, metadata).")}</p>}
        {scope === "instance" && admin && (
          <label className="flex items-center gap-2 text-sm">
            <input type="checkbox" checked={isDefault} disabled={store?.isDefault ?? false} onChange={(e) => setIsDefault(e.target.checked)} />
            {t("Mặc định cho workspace mới")}
          </label>
        )}
      </div>
    </Sheet>
  );
}
