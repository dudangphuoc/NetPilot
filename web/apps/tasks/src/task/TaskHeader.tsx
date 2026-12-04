import { useState } from "react";
import { Link } from "@tanstack/react-router";
import { Check, Link2, Maximize2, MessageSquare, SlidersHorizontal, X } from "lucide-react";
import { cx, t } from "@copilot/ui";
import { useProject } from "../ProjectScope";
import { readStored, viewKey } from "../taskData";
import { TaskMenu } from "./TaskMenu";

export function TaskHeader({ itemId, itemKey, canDelete, chatOpen, onToggleChat, full, propsOpen, onToggleProps }: {
  itemId: string; itemKey: string; canDelete: boolean; chatOpen: boolean; onToggleChat: () => void; full?: boolean; propsOpen: boolean; onToggleProps: () => void;
}) {
  const project = useProject();
  const viewId = readStored(viewKey(project.id));
  const [copied, setCopied] = useState(false);
  const copy = () => {
    void navigator.clipboard.writeText(window.location.href).then(() => { setCopied(true); setTimeout(() => setCopied(false), 1500); });
  };
  const close = viewId
    ? <Link to="/p/$projectId/v/$viewId" params={{ projectId: project.id, viewId }} data-pc="hitem" className="btn-ghost h-8 px-2 py-0" aria-label={t("Đóng")} title={t("Đóng")}><X size={16} /></Link>
    : <Link to="/p/$projectId" params={{ projectId: project.id }} data-pc="hitem" className="btn-ghost h-8 px-2 py-0" aria-label={t("Đóng")} title={t("Đóng")}><X size={16} /></Link>;
  return (
    <div data-pc="header" className="flex h-12 items-center gap-1 border-b border-line">
      <span data-pc="hitem" className="mono inline-flex h-8 items-center text-sm leading-none text-fg-muted">{itemKey}</span>
      <button type="button" data-pc="hitem" className="btn-ghost h-8 px-2 py-0" onClick={copy} title={t("Sao chép link")} aria-label={t("Sao chép link")}>
        {copied ? <Check size={14} className="text-success" /> : <Link2 size={14} />}
      </button>
      {!full && itemId && (
        <Link to="/p/$projectId/i/$itemId/full" params={{ projectId: project.id, itemId }} data-pc="hitem" className="btn-ghost h-8 px-2 py-0" title={t("Mở toàn trang")} aria-label={t("Mở toàn trang")}>
          <Maximize2 size={14} />
        </Link>
      )}
      <div className="ml-auto flex items-center gap-1">
        <button type="button" data-pc="hitem" className={cx("btn-ghost h-8 py-0 text-sm", chatOpen && "bg-surface-2")} aria-pressed={chatOpen} onClick={onToggleChat}>
          <MessageSquare size={14} />{t("Hỏi Copilot")}
        </button>
        <button type="button" data-pc="hitem" className={cx("btn-ghost h-8 py-0 text-sm", propsOpen && "bg-surface-2")} aria-pressed={propsOpen} onClick={onToggleProps} disabled={!itemId}>
          <SlidersHorizontal size={14} />{t("Thuộc tính")}
        </button>
        {canDelete && itemId && <TaskMenu itemId={itemId} itemKey={itemKey} />}
        {close}
      </div>
    </div>
  );
}
