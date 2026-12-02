import { useState, type ReactNode } from "react";
import { useMutation } from "@tanstack/react-query";
import { api, errorMessage, type KnowledgeConnector } from "@copilot/client";
import { cx, ErrorBox, Field, Sheet, t, useWorkspaceId } from "@copilot/ui";
import { connectorExtensions, connectorKindLabel, connectorKinds, connectorScopeLabel, type ConnectorDraft, type ConnectorKind, type ConnectorScope, type ConnectorTest } from "./ConnectorFormat";
import { ConnectorSchedule } from "./ConnectorSchedule";
import { ContextTargetField } from "./ContextTargetField";

const contextExtensions = [".md", ".txt"];

const gitBase: Record<string, string> = { github: "https://api.github.com", gitlab: "https://gitlab.com", gitea: "https://gitea.example.com" };

function Text({ label, value, onChange, placeholder, mono = true }: { label: string; value: string; onChange: (v: string) => void; placeholder?: string; mono?: boolean }) {
  return <Field label={label}><input className={cx("input", mono && "mono")} placeholder={placeholder} value={value} onChange={(e) => onChange(e.target.value)} /></Field>;
}

function Hint({ children }: { children: ReactNode }) {
  return <p className="-mt-2 text-xs text-fg-muted">{children}</p>;
}

function initialExtensions(config: Record<string, string> | undefined): string[] {
  const raw = config?.extensions?.trim();
  if (!raw) return connectorExtensions;
  const chosen = raw.split(",").map((x) => x.trim().toLowerCase()).filter(Boolean);
  return connectorExtensions.filter((x) => chosen.includes(x));
}

export function ConnectorForm({ connector, scopes, defaultZone, onClose, onSaved }: {
  connector: KnowledgeConnector | null; scopes: ConnectorScope[]; defaultZone: string; onClose: () => void; onSaved: (c: KnowledgeConnector | undefined, created: boolean) => void;
}) {
  const ws = useWorkspaceId();
  const editing = connector !== null;
  const [scope, setScope] = useState<string>(connector?.scope ?? scopes[0] ?? "private");
  const [kind, setKind] = useState<string>(connector?.kind ?? "s3");
  const [name, setName] = useState(connector?.name ?? "");
  const [config, setConfig] = useState<Record<string, string>>(() => {
    const { extensions: _, ...rest } = connector?.config ?? {};
    return rest;
  });
  const [extensions, setExtensions] = useState<string[]>(() => initialExtensions(connector?.config));
  const [secret, setSecret] = useState("");
  const [cron, setCron] = useState(connector?.cron ?? "");
  const [timezone, setTimezone] = useState(connector?.timezone || defaultZone);
  const [enabled, setEnabled] = useState(connector?.enabled ?? true);
  const [keepDeleted, setKeepDeleted] = useState(connector?.keepDeleted ?? false);
  const [maxDocuments, setMaxDocuments] = useState(String(connector?.maxDocuments ?? 0));
  const [test, setTest] = useState<{ key: string; result: ConnectorTest } | null>(null);
  const [target, setTarget] = useState(connector?.target || "sources");
  const [packId, setPackId] = useState(connector?.contextPackId ?? "");
  const push = kind === "push";
  const field = (key: string) => config[key] ?? "";
  const set = (key: string) => (value: string) => setConfig((c) => ({ ...c, [key]: value }));
  const changeKind = (next: string) => {
    setKind(next);
    setConfig({});
    setSecret("");
    setExtensions(target === "context" ? contextExtensions : connectorExtensions);
    setTest(null);
    if (next === "push") setCron("");
  };
  const changeTarget = (next: string) => {
    setTarget(next);
    setPackId("");
    setExtensions(next === "context" ? contextExtensions : connectorExtensions);
  };
  const draft = (): ConnectorDraft => {
    const cfg: Record<string, string> = {};
    if (!push) {
      for (const [k, v] of Object.entries(config)) if (v.trim() !== "") cfg[k] = v.trim();
      if (extensions.length < connectorExtensions.length) cfg.extensions = extensions.join(",");
      if (kind === "git" && !cfg.provider) cfg.provider = "github";
    }
    return {
      workspaceId: connector?.workspaceId || ws, id: connector?.id ?? "", name: name.trim(), kind, scope, config: cfg, secret: push ? "" : secret,
      cron: push ? "" : cron.trim(), timezone: timezone.trim() || defaultZone, enabled, keepDeleted: !push && keepDeleted,
      maxDocuments: push ? 0 : Number(maxDocuments.trim() || "0"),
      target, contextPackId: target === "context" ? packId : "",
    };
  };
  const save = useMutation({
    mutationFn: () => api.knowledge.saveConnector(draft()),
    onSuccess: (r) => onSaved(r.connector, !editing),
  });
  const check = useMutation({
    gcTime: 0,
    mutationFn: async (d: ConnectorDraft) => {
      try {
        const r = await api.knowledge.testConnector({ connector: d, scheduleOnly: false });
        return { key: JSON.stringify(d), result: { ok: r.ok, message: r.message, sample: r.sample } };
      } catch (e) {
        return { key: JSON.stringify(d), result: { ok: false, message: errorMessage(e), sample: [] } };
      }
    },
    onSuccess: setTest,
  });
  const needsSecret = kind === "s3" && !(editing && connector.hasSecret);
  const maxOk = /^\d+$/.test(maxDocuments.trim() || "0");
  const valid = name.trim() !== "" && maxOk && (target !== "context" || packId !== "") && (push || extensions.length > 0) && (
    kind === "s3" ? field("endpoint").trim() !== "" && field("bucket").trim() !== "" && field("access_key").trim() !== "" && (!needsSecret || secret !== "")
    : kind === "git" ? field("repo").trim() !== "" && (field("provider") !== "gitea" || field("base_url").trim() !== "")
    : kind === "web" ? field("url").trim() !== "" && /^\d*$/.test(field("max_pages").trim())
    : true);
  const keep = editing && connector.hasSecret ? (connector.secretHint ? t("Để trống = giữ bí mật hiện tại ({hint})", { hint: connector.secretHint }) : t("Để trống = giữ bí mật hiện tại")) : "";
  const secretInput = (label: string, placeholder: string) => (
    <>
      <Field label={label}><input className="input mono" type="password" autoComplete="new-password" placeholder={editing && connector.secretHint ? connector.secretHint : placeholder} value={secret} onChange={(e) => setSecret(e.target.value)} /></Field>
      {keep && <Hint>{keep}</Hint>}
    </>
  );
  const shown = test && test.key === JSON.stringify(draft()) ? test.result : null;
  const provider = field("provider") || "github";
  return (
    <Sheet title={editing ? t("Sửa connector {name}", { name: connector.name }) : t("Thêm connector")} onClose={onClose}
      footer={<>
        {!push && <button className="btn-ghost" disabled={!valid || check.isPending} onClick={() => check.mutate(draft())}>{check.isPending ? t("Đang kiểm tra…") : t("Kiểm tra")}</button>}
        <button className="btn-ghost" onClick={onClose}>{t("Huỷ")}</button>
        <button className="btn-primary" disabled={!valid || save.isPending} onClick={() => save.mutate()}>{save.isPending ? t("Đang lưu…") : t("Lưu")}</button>
      </>}>
      <div className="space-y-3">
        <ErrorBox error={save.error ? errorMessage(save.error) : null} />
        {shown && (
          <div className={cx("rounded-md border px-3 py-2 text-sm break-words", shown.ok ? "border-success/30 bg-success/10 text-success" : "border-danger/30 bg-danger/10 text-danger")}>
            <div>{shown.ok ? t("Đọc được nguồn.") : shown.message}</div>
            {shown.ok && shown.sample.length > 0 && <ul className="mt-1 space-y-0.5 text-xs text-fg-muted">{shown.sample.map((s) => <li key={s} className="mono break-all">{s}</li>)}</ul>}
            {shown.ok && shown.sample.length === 0 && <div className="mt-1 text-xs text-fg-muted">{t("Nguồn chưa có tài liệu nào khớp.")}</div>}
          </div>
        )}
        <div className="grid gap-3 sm:grid-cols-2">
          <Field label={t("Phạm vi")}>
            <select className="input" value={scope} disabled={editing} onChange={(e) => { setScope(e.target.value); setPackId(""); }}>
              {(editing ? [scope] : scopes).map((s) => <option key={s} value={s}>{connectorScopeLabel(s)}</option>)}
            </select>
          </Field>
          <Field label={t("Loại")}>
            <select className="input" value={kind} disabled={editing} onChange={(e) => changeKind(e.target.value as ConnectorKind)}>
              {connectorKinds.map((k) => <option key={k} value={k}>{connectorKindLabel(k)}</option>)}
            </select>
          </Field>
        </div>
        <ContextTargetField target={target} packId={packId} scope={scope} workspaceId={connector?.workspaceId || ws} locked={editing}
          onTarget={changeTarget} onPack={setPackId} />
        {target !== "context" && <p className="text-xs text-fg-muted">
          {scope === "workspace" ? t("Tài liệu vào kho dùng chung của workspace; mọi thành viên tra cứu được.")
            : scope === "private" ? t("Tài liệu chỉ bạn tra cứu được.")
            : t("Tài liệu dùng cho mọi workspace.")}
        </p>}
        <Text label={t("Tên")} value={name} onChange={setName} mono={false} />
        {kind === "s3" && (
          <>
            <Text label="Endpoint" value={field("endpoint")} onChange={set("endpoint")} placeholder="https://minio.example.com" />
            <div className="grid gap-3 sm:grid-cols-2">
              <Text label="Bucket" value={field("bucket")} onChange={set("bucket")} placeholder="docs" />
              <Text label={t("Tiền tố (tuỳ chọn)")} value={field("prefix")} onChange={set("prefix")} placeholder="handbook/" />
              <Text label="Region" value={field("region")} onChange={set("region")} placeholder="us-east-1" />
              <Text label="Access key" value={field("access_key")} onChange={set("access_key")} />
            </div>
            {secretInput("Secret key", "")}
            <p className="text-xs text-fg-muted">{t("Chỉ hỗ trợ kiểu đường dẫn (path-style), hợp với MinIO và đa số dịch vụ tương thích S3.")}</p>
          </>
        )}
        {kind === "git" && (
          <>
            <div className="grid gap-3 sm:grid-cols-2">
              <Field label={t("Nhà cung cấp")}>
                <select className="input" value={provider} onChange={(e) => setConfig((c) => ({ ...c, provider: e.target.value, base_url: "" }))}>
                  <option value="github">GitHub</option>
                  <option value="gitlab">GitLab</option>
                  <option value="gitea">Gitea</option>
                </select>
              </Field>
              <Text label={provider === "gitea" ? "Base URL" : t("Base URL (tuỳ chọn)")} value={field("base_url")} onChange={set("base_url")} placeholder={gitBase[provider]} />
              <Text label="Repo" value={field("repo")} onChange={set("repo")} placeholder={provider === "gitlab" ? "group/sub/repo" : "owner/repo"} />
              <Text label={t("Nhánh")} value={field("branch")} onChange={set("branch")} placeholder="main" />
            </div>
            <Text label={t("Thư mục con (tuỳ chọn)")} value={field("path")} onChange={set("path")} placeholder="docs" />
            {secretInput(t("Token đọc (tuỳ chọn)"), t("Repo công khai không cần token"))}
          </>
        )}
        {kind === "web" && (
          <>
            <Text label="URL" value={field("url")} onChange={set("url")} placeholder="https://example.com/sitemap.xml" />
            <div className="grid gap-3 sm:grid-cols-2">
              <Field label={t("Chế độ")}>
                <select className="input" value={field("mode") || "page"} onChange={(e) => set("mode")(e.target.value)}>
                  <option value="page">{t("Một trang")}</option>
                  <option value="sitemap">Sitemap</option>
                </select>
              </Field>
              {(field("mode") || "page") === "sitemap" && <Text label={t("Số trang tối đa")} value={field("max_pages")} onChange={set("max_pages")} placeholder="100" />}
            </div>
            <p className="text-xs text-fg-muted">{t("Chỉ lấy trang cùng tên miền với URL; nhận HTML, text, Markdown và PDF.")}</p>
          </>
        )}
        {!push && (
          <Field label={t("Loại tệp")}>
            <div className="flex flex-wrap gap-x-3 gap-y-1">
              {connectorExtensions.map((x) => (
                <label key={x} className="flex items-center gap-1 text-sm mono">
                  <input type="checkbox" checked={extensions.includes(x)}
                    onChange={(e) => setExtensions((cur) => (e.target.checked ? connectorExtensions.filter((y) => y === x || cur.includes(y)) : cur.filter((y) => y !== x)))} />
                  {x}
                </label>
              ))}
            </div>
          </Field>
        )}
        {(kind === "s3" || kind === "git" || kind === "web") && scope !== "instance" && <p className="text-xs text-fg-muted">{t("Connector không được trỏ tới địa chỉ nội bộ (loopback, mạng riêng, metadata).")}</p>}
        {push && <p className="text-xs text-fg-muted">{t("Sau khi lưu, hệ thống của bạn đẩy tài liệu qua API bằng id của connector; xem hướng dẫn ở danh sách.")}</p>}
        <ConnectorSchedule cron={cron} timezone={timezone} kind={kind} scope={scope} disabled={push} onChange={(c, z) => { setCron(c); setTimezone(z); }} />
        {!push && (
          <>
            <Field label={t("Số tài liệu mới/đổi tối đa mỗi lần")}><input className="input tabular-nums" inputMode="numeric" value={maxDocuments} onChange={(e) => setMaxDocuments(e.target.value)} /></Field>
            <Hint>{t("0 = mặc định của server; phần còn lại đồng bộ ở lần sau.")}</Hint>
            <label className="flex items-start gap-2 text-sm">
              <input type="checkbox" className="mt-1" checked={keepDeleted} onChange={(e) => setKeepDeleted(e.target.checked)} />
              <span>{t("Giữ tài liệu đã xoá ở nguồn")}<span className="block text-xs text-fg-muted">{t("Mặc định tài liệu biến mất ở nguồn sẽ bị xoá khỏi tri thức.")}</span></span>
            </label>
            <label className="flex items-center gap-2 text-sm">
              <input type="checkbox" checked={enabled} onChange={(e) => setEnabled(e.target.checked)} />
              {t("Bật lịch tự động")}
            </label>
          </>
        )}
        {!push && kind !== "web" && <p className="text-xs text-fg-muted">{t("Bí mật được niêm phong ở server và không bao giờ hiện lại, chỉ hiện 4 ký tự cuối.")}</p>}
      </div>
    </Sheet>
  );
}
