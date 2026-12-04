import { useState } from "react";
import { Link } from "@tanstack/react-router";
import { Check, Link2, MessageSquare, X } from "lucide-react";
import { cx, t } from "@copilot/ui";
import { useProject } from "../ProjectScope";
import { readStored, viewKey } from "../taskData";

export function TaskHeader({ itemKey, chatOpen, onToggleChat }: { itemKey: string; chatOpen: boolean; onToggleChat: () => void }) {
  const project = useProject();
  const viewId = readStored(viewKey(project.id));
  const [copied, setCopied] = useState(false);
  const copy = () => {
    void navigator.clipboard.writeText(window.location.href).then(() => { setCopied(true); setTimeout(() => setCopied(false), 1500); });
  };
  const close = viewId
    ? <Link to="/p/$projectId/v/$viewId" params={{ projectId: project.id, viewId }} className="btn-ghost h-8 px-2" aria-label={t("Đóng")} title={t("Đóng")}><X size={16} /></Link>
    : <Link to="/p/$projectId" params={{ projectId: project.id }} className="btn-ghost h-8 px-2" aria-label={t("Đóng")} title={t("Đóng")}><X size={16} /></Link>;
  return (
    <div className="flex h-10 items-center gap-1 border-b border-line pb-2">
      <span className="mono inline-flex h-8 items-center text-sm leading-none text-fg-muted">{itemKey}</span>
      <button type="button" className="btn-ghost h-8 px-2" onClick={copy} title={t("Sao chép link")} aria-label={t("Sao chép link")}>
        {copied ? <Check size={14} className="text-success" /> : <Link2 size={14} />}
      </button>
      <div className="ml-auto flex items-center gap-1">
        <button type="button" className={cx("btn-ghost h-8 text-sm", chatOpen && "bg-surface-2")} aria-pressed={chatOpen} onClick={onToggleChat}>
          <MessageSquare size={14} />{t("Hỏi Copilot")}
        </button>
        {close}
      </div>
    </div>
  );
}
