import { useEffect, useRef, useState, type ClipboardEvent, type DragEvent, type KeyboardEvent, type ReactNode } from "react";
import { Bold, Code, Heading2, Italic, Link2, List, ListChecks, Loader2, Paperclip, Quote, Table } from "lucide-react";
import { cx, Empty, ErrorBox, t } from "@copilot/ui";
import { Markdown } from "../Markdown";
import { applyAction, insertAt, shortcut, type Edit, type ToolbarAction } from "./toolbar";
import { markdownFor, useUploads, type UploadTarget } from "./useUploads";

type Props = {
  value: string;
  onChange: (value: string) => void;
  placeholder?: string;
  tall?: boolean;
  upload?: UploadTarget;
  autoFocus?: boolean;
  onSubmit?: () => void;
};

const TOOLS: { action: ToolbarAction; icon: ReactNode; label: string }[] = [
  { action: "bold", icon: <Bold size={14} />, label: "Đậm (Ctrl+B)" },
  { action: "italic", icon: <Italic size={14} />, label: "Nghiêng (Ctrl+I)" },
  { action: "heading", icon: <Heading2 size={14} />, label: "Tiêu đề phụ" },
  { action: "list", icon: <List size={14} />, label: "Danh sách" },
  { action: "checklist", icon: <ListChecks size={14} />, label: "Checklist" },
  { action: "quote", icon: <Quote size={14} />, label: "Trích dẫn" },
  { action: "code", icon: <Code size={14} />, label: "Code" },
  { action: "link", icon: <Link2 size={14} />, label: "Link (Ctrl+K)" },
  { action: "table", icon: <Table size={14} />, label: "Chèn bảng" },
];

export function RichTextEditor({ value, onChange, placeholder, tall, upload, autoFocus, onSubmit }: Props) {
  const area = useRef<HTMLTextAreaElement>(null);
  const picker = useRef<HTMLInputElement>(null);
  const latest = useRef(value);
  latest.current = value;
  const [tab, setTab] = useState<"write" | "preview">("write");
  const [dragging, setDragging] = useState(false);
  const uploads = useUploads(upload);
  const height = tall ? "min-h-96" : "min-h-32";

  useEffect(() => { if (autoFocus) area.current?.focus(); }, [autoFocus]);

  const selection = (): Edit => {
    const el = area.current;
    return { value: latest.current, start: el?.selectionStart ?? latest.current.length, end: el?.selectionEnd ?? latest.current.length };
  };
  const commit = (e: Edit) => {
    latest.current = e.value;
    onChange(e.value);
    requestAnimationFrame(() => { const el = area.current; if (el) { el.focus(); el.setSelectionRange(e.start, e.end); } });
  };
  const run = (action: ToolbarAction) => { setTab("write"); commit(applyAction(action, selection())); };

  const attach = async (files: File[]) => {
    for (const file of files) {
      const image = file.type.startsWith("image/");
      const done = await uploads.upload(file, image);
      if (done) commit(insertAt(selection(), `${markdownFor(done)}\n`));
    }
  };

  const onKeyDown = (e: KeyboardEvent<HTMLTextAreaElement>) => {
    if (!(e.ctrlKey || e.metaKey)) return;
    if (e.key === "Enter" && onSubmit) { e.preventDefault(); onSubmit(); return; }
    const action = shortcut(e.key);
    if (action) { e.preventDefault(); run(action); }
  };
  const onPaste = (e: ClipboardEvent<HTMLTextAreaElement>) => {
    if (!upload) return;
    const files = [...e.clipboardData.files];
    if (files.length === 0) return;
    e.preventDefault();
    void attach(files);
  };
  const onDrop = (e: DragEvent<HTMLTextAreaElement>) => {
    setDragging(false);
    if (!upload || e.dataTransfer.files.length === 0) return;
    e.preventDefault();
    void attach([...e.dataTransfer.files]);
  };

  const writer = (
    <textarea ref={area} className={cx("input w-full resize-y text-sm", height, dragging && "border-primary")} value={value} placeholder={placeholder}
      onChange={(e) => onChange(e.target.value)} onKeyDown={onKeyDown} onPaste={onPaste} onDrop={onDrop}
      onDragOver={(e) => { if (upload) { e.preventDefault(); setDragging(true); } }} onDragLeave={() => setDragging(false)} />
  );
  const preview = (
    <div className={cx("overflow-y-auto rounded-md border border-line px-3 py-2", height)}>
      {value.trim() ? <Markdown text={value} /> : <Empty>{t("Chưa có nội dung.")}</Empty>}
    </div>
  );

  return (
    <div className="@container rounded-md">
      <div className="mb-1 flex flex-wrap items-center gap-0.5">
        {TOOLS.map((tool) => (
          <button key={tool.action} type="button" className="btn-ghost h-7 px-1.5" title={t(tool.label)} aria-label={t(tool.label)}
            onMouseDown={(e) => e.preventDefault()} onClick={() => run(tool.action)}>{tool.icon}</button>
        ))}
        {upload && (
          <>
            <button type="button" className="btn-ghost h-7 px-1.5" title={t("Đính kèm tệp")} aria-label={t("Đính kèm tệp")} onClick={() => picker.current?.click()}>
              <Paperclip size={14} />
            </button>
            <input ref={picker} type="file" multiple hidden onChange={(e) => { const files = [...(e.target.files ?? [])]; e.target.value = ""; void attach(files); }} />
          </>
        )}
        <span className="ml-auto flex gap-0.5 text-xs @3xl:hidden">
          <button type="button" className={cx("rounded px-2 py-0.5", tab === "write" ? "bg-surface-2 text-fg" : "text-fg-muted")} onClick={() => setTab("write")}>{t("Viết")}</button>
          <button type="button" className={cx("rounded px-2 py-0.5", tab === "preview" ? "bg-surface-2 text-fg" : "text-fg-muted")} onClick={() => setTab("preview")}>{t("Xem trước")}</button>
        </span>
      </div>
      {uploads.chips.length > 0 && (
        <div className="mb-1 flex flex-wrap gap-1">
          {uploads.chips.map((c) => <span key={c.id} className="badge inline-flex items-center gap-1 bg-sky-100 text-sky-700"><Loader2 size={12} className="animate-spin" />{c.name}</span>)}
        </div>
      )}
      <ErrorBox error={uploads.error} />
      <div className="grid gap-2 @3xl:grid-cols-2">
        <div className={cx(tab === "preview" && "hidden @3xl:block")}>{writer}</div>
        <div className={cx(tab === "write" && "hidden @3xl:block")}>{preview}</div>
      </div>
    </div>
  );
}
