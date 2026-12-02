import { useState } from "react";
import { useMutation } from "@tanstack/react-query";
import { api, errorMessage, type ContextPack } from "@copilot/client";
import { ErrorBox, Field, Sheet, t, useWorkspaceId } from "@copilot/ui";
import { layerHint, layerLabel, packNamePattern, serverNamePattern, type ContextLayer } from "./ContextFormat";

export function ContextPackForm({ pack, layer: initialLayer, layers, onClose, onSaved }: {
  pack: ContextPack | null; layer: ContextLayer; layers: ContextLayer[]; onClose: () => void; onSaved: () => void;
}) {
  const ws = useWorkspaceId();
  const editing = pack !== null;
  const [layer, setLayer] = useState<string>(pack?.layer ?? initialLayer);
  const [name, setName] = useState(pack?.name ?? "");
  const [title, setTitle] = useState(pack?.title ?? "");
  const [description, setDescription] = useState(pack?.description ?? "");
  const [autoInject, setAutoInject] = useState(pack?.autoInject ?? false);
  const [mcpServer, setMcpServer] = useState(pack?.mcpServer ?? "");
  const save = useMutation({
    mutationFn: () => api.context.saveContextPack({
      id: pack?.id ?? "", layer, workspaceId: layer === "shared" ? "" : pack?.workspaceId || ws, name: name.trim(), title: title.trim(),
      description: description.trim(), autoInject, mcpServer: mcpServer.trim(),
    }),
    onSuccess: onSaved,
  });
  const nameOk = packNamePattern.test(name.trim());
  const serverOk = mcpServer.trim() === "" || serverNamePattern.test(mcpServer.trim());
  const valid = nameOk && serverOk && title.trim().length <= 200 && description.trim().length <= 2000;
  return (
    <Sheet title={editing ? t("Sửa pack {name}", { name: pack.name }) : t("Thêm context pack")} onClose={onClose}
      footer={<>
        <button className="btn-ghost" onClick={onClose}>{t("Huỷ")}</button>
        <button className="btn-primary" disabled={!valid || save.isPending} onClick={() => save.mutate()}>{save.isPending ? t("Đang lưu…") : t("Lưu")}</button>
      </>}>
      <div className="space-y-3">
        <ErrorBox error={save.error ? errorMessage(save.error) : null} />
        <Field label={t("Lớp")}>
          <select className="input" value={layer} disabled={editing} onChange={(e) => setLayer(e.target.value)}>
            {(editing ? [layer] : layers).map((l) => <option key={l} value={l}>{layerLabel(l)}</option>)}
          </select>
        </Field>
        <p className="-mt-2 text-xs text-fg-muted">{layerHint(layer)}</p>
        <Field label={t("Tên (slug trong URI)")}>
          <input className="input mono" value={name} placeholder="house-rules" onChange={(e) => setName(e.target.value)} />
        </Field>
        <p className="-mt-2 text-xs text-fg-muted break-all">
          {name.trim() && !nameOk ? t("Chỉ chữ thường, số và dấu gạch ngang; tối đa 64 ký tự.") : `context://${layer}/${name.trim() || "…"}/…`}
        </p>
        <Field label={t("Tiêu đề")}><input className="input" value={title} maxLength={200} onChange={(e) => setTitle(e.target.value)} /></Field>
        <Field label={t("Mô tả")}><textarea className="input min-h-20" value={description} maxLength={2000} onChange={(e) => setDescription(e.target.value)} /></Field>
        <label className="flex items-start gap-2 text-sm">
          <input type="checkbox" className="mt-1" checked={autoInject} onChange={(e) => setAutoInject(e.target.checked)} />
          <span>{t("Tự nạp vào mọi lượt chạy")}<span className="block text-xs text-fg-muted">{t("Mục lục và tóm tắt của pack được đưa vào lượt chạy của chuyên gia trong ngân sách token của lớp.")}</span></span>
        </label>
        <Field label={t("Gắn cho MCP server (tuỳ chọn)")}>
          <input className="input mono" value={mcpServer} placeholder="github" onChange={(e) => setMcpServer(e.target.value)} />
        </Field>
        <p className="-mt-2 text-xs text-fg-muted">
          {serverOk ? t("Khi chuyên gia nạp tool của server có tên này, nội dung pack được gắn kèm. Đổi tên server ở workspace thì phải sửa ô này.")
            : t("Tên server chỉ gồm chữ thường, số và dấu gạch ngang; tối đa 24 ký tự.")}
        </p>
      </div>
    </Sheet>
  );
}
