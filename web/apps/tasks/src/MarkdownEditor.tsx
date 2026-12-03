import { useState } from "react";
import { cx, Empty, t } from "@copilot/ui";
import { Markdown } from "./Markdown";

export function MarkdownEditor({ value, onChange, placeholder, tall }: { value: string; onChange: (v: string) => void; placeholder?: string; tall?: boolean }) {
  const [preview, setPreview] = useState(false);
  return (
    <div>
      <div className="mb-1 flex gap-1 text-xs">
        <button type="button" className={cx("rounded px-2 py-0.5", !preview ? "bg-surface-2 text-fg" : "text-fg-muted")} onClick={() => setPreview(false)}>{t("Viết")}</button>
        <button type="button" className={cx("rounded px-2 py-0.5", preview ? "bg-surface-2 text-fg" : "text-fg-muted")} onClick={() => setPreview(true)}>{t("Xem trước")}</button>
      </div>
      {preview ? (
        <div className={cx("overflow-y-auto rounded-md border border-line p-3", tall ? "min-h-96" : "min-h-28")}>
          {value.trim() ? <Markdown text={value} /> : <Empty>{t("Chưa có nội dung.")}</Empty>}
        </div>
      ) : (
        <textarea className={cx("input mono text-xs", tall ? "min-h-96" : "min-h-28")} value={value} placeholder={placeholder} onChange={(e) => onChange(e.target.value)} />
      )}
    </div>
  );
}
