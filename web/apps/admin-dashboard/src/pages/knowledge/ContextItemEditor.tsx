import { useState } from "react";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { api, errorMessage, type ContextItem, type ContextPack } from "@copilot/client";
import { Badge, ErrorBox, Field, Sheet, Skeleton, StatusBadge, t } from "@copilot/ui";
import { contextKinds, embedTone, estimateTokens, maxContentBytes, utf8Bytes } from "./ContextFormat";
import { ContextVersions } from "./ContextVersions";

type Draft = { path: string; kind: string; title: string; summary: string; content: string };

function draftOf(item: ContextItem | undefined): Draft {
  if (!item) return { path: "", kind: "", title: "", summary: "", content: "" };
  return { path: item.path, kind: item.kind, title: item.title, summary: item.summaryManual ? item.summary : "", content: item.content };
}

function pathError(path: string): string | null {
  if (path.length === 0 || path.length > 512) return t("Đường dẫn dài 1–512 ký tự.");
  if (path.startsWith("/") || path.includes("\\") || /[\u0000-\u001f\u007f]/.test(path)) return t("Đường dẫn không bắt đầu bằng /, không chứa \\ hay ký tự điều khiển.");
  if (path.split("/").some((s) => s === "." || s === "..")) return t("Đường dẫn không chứa đoạn . hoặc ..");
  return null;
}

function EditorForm({ pack, item, onClose, onSaved }: { pack: ContextPack; item: ContextItem | undefined; onClose: () => void; onSaved: (id: string) => void }) {
  const [d, setD] = useState<Draft>(() => draftOf(item));
  const [showVersions, setShowVersions] = useState(false);
  const [touched, setTouched] = useState<{ kind: boolean; title: boolean }>({ kind: false, title: false });
  const set = (key: keyof Draft) => (value: string) => {
    if (key === "kind" || key === "title") setTouched((x) => ({ ...x, [key]: true }));
    setD((x) => ({ ...x, [key]: value }));
  };
  const readOnly = !pack.editable;
  const save = useMutation({
    mutationFn: (x: Draft) => api.context.saveContextItem({ id: item?.id ?? "", packId: pack.id, path: x.path.trim(), kind: x.kind, title: x.title, summary: x.summary.trim(), content: x.content }),
    onSuccess: (r) => onSaved(r.item?.id ?? item?.id ?? ""),
  });
  const bytes = utf8Bytes(d.content);
  const badPath = pathError(d.path.trim());
  const valid = !badPath && bytes <= maxContentBytes && d.title.trim().length <= 200 && d.summary.trim().length <= 2000;
  const title = item ? item.title : t("Thêm item");
  return (
    <Sheet title={title} subtitle={item?.uri} onClose={onClose} wide
      footer={readOnly ? <button className="btn-ghost" onClick={onClose}>{t("Đóng")}</button> : <>
        <button className="btn-ghost" onClick={onClose}>{t("Huỷ")}</button>
        <button className="btn-primary" disabled={!valid || save.isPending} onClick={() => save.mutate({ ...d, kind: touched.kind || item?.kindManual ? d.kind : "", title: touched.title ? d.title.trim() : "" })}>{save.isPending ? t("Đang lưu…") : t("Lưu")}</button>
      </>}>
      <div className="space-y-3">
        <ErrorBox error={save.error ? errorMessage(save.error) : null} />
        {item && (
          <div className="flex flex-wrap items-center gap-1.5 text-xs text-fg-muted">
            <Badge>v{item.version}</Badge>
            <StatusBadge status={embedTone[item.embedStatus] ?? item.embedStatus} />
            {item.stale && <Badge tone="amber">{t("Lâu không dùng")}</Badge>}
            {item.connectorId && <span>{t("Do connector đồng bộ; sửa tay sẽ bị ghi đè khi nguồn đổi.")}</span>}
            {item.embedError && <span className="text-danger break-words">{item.embedError}</span>}
          </div>
        )}
        <Field label={t("Đường dẫn")}><input className="input mono" value={d.path} readOnly={readOnly} placeholder="skills/plan-authoring/SKILL.md" onChange={(e) => set("path")(e.target.value)} /></Field>
        {d.path.trim() !== "" && badPath && <p className="-mt-2 text-xs text-danger">{badPath}</p>}
        <div className="grid gap-3 sm:grid-cols-2">
          <Field label={t("Loại")}>
            <select className="input" value={d.kind} disabled={readOnly} onChange={(e) => set("kind")(e.target.value)}>
              <option value="">{t("Tự động (theo đường dẫn)")}</option>
              {contextKinds.map((k) => <option key={k} value={k}>{k}</option>)}
            </select>
          </Field>
          <Field label={t("Tiêu đề")}><input className="input" value={d.title} readOnly={readOnly} maxLength={200} placeholder={t("Để trống = tự động")} onChange={(e) => set("title")(e.target.value)} /></Field>
        </div>
        <Field label={t("Tóm tắt")}>
          <textarea className="input min-h-16" value={d.summary} readOnly={readOnly} maxLength={2000} placeholder={item && !item.summaryManual ? item.summary : t("Để trống = lấy description của frontmatter hoặc đoạn đầu")}
            onChange={(e) => set("summary")(e.target.value)} />
        </Field>
        {item && !item.summaryManual && <p className="-mt-2 text-xs text-fg-muted">{t("Tóm tắt đang tự động; nhập vào ô trên để ghi đè.")}</p>}
        <Field label={t("Nội dung")}>
          <textarea className="input mono min-h-72 text-xs" value={d.content} readOnly={readOnly} spellCheck={false} onChange={(e) => set("content")(e.target.value)} />
        </Field>
        <div className="-mt-2 flex flex-wrap justify-between gap-2 text-xs text-fg-muted">
          <span className="tabular-nums">{t("≈ {n} token", { n: estimateTokens(d.content) })}</span>
          <span className={bytes > maxContentBytes ? "tabular-nums text-danger" : "tabular-nums"}>{t("{n} / {max} byte", { n: bytes, max: maxContentBytes })}</span>
        </div>
        {item && (
          <div className="border-t border-line pt-3">
            <button className="btn-ghost px-2 py-0.5 text-xs" onClick={() => setShowVersions((x) => !x)}>{showVersions ? t("Ẩn lịch sử phiên bản") : t("Lịch sử phiên bản")}</button>
            {showVersions && (
              <ContextVersions item={item} canRestore={pack.editable} restoring={save.isPending}
                onRestore={(content) => save.mutate({ ...draftOf(item), kind: item?.kindManual ? item.kind : "", title: "", content })} />
            )}
          </div>
        )}
      </div>
    </Sheet>
  );
}

export function ContextItemEditor({ pack, id, onClose, onSaved }: { pack: ContextPack; id: string | null; onClose: () => void; onSaved: () => void }) {
  const queries = useQueryClient();
  const q = useQuery({ queryKey: ["context-item", id, 0], queryFn: () => api.context.getContextItem({ id: id ?? "", version: 0 }), enabled: id !== null, gcTime: 0 });
  const done = (saved: string) => {
    onSaved();
    void queries.invalidateQueries({ queryKey: ["context-versions", saved] });
    onClose();
  };
  if (id !== null && !q.data) {
    return (
      <Sheet title="…" onClose={onClose} wide>
        {q.error ? <ErrorBox error={errorMessage(q.error)} /> : <Skeleton rows={6} />}
      </Sheet>
    );
  }
  return <EditorForm key={`${id ?? "new"}-${q.data?.item?.version ?? 0}`} pack={pack} item={q.data?.item} onClose={onClose} onSaved={done} />;
}
