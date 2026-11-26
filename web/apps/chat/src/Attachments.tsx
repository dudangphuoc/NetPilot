import { useState } from "react";
import { FileText, Image as ImageIcon, Loader2, X } from "lucide-react";
import { api, errorMessage } from "@copilot/client";
import { cx, t } from "@copilot/ui";

const manifest = /^📎 (.+) · (.+) · (\d+) B · file:([0-9a-f-]{36})$/;
export type Attached = { id: string; name: string; mediaType: string; size: number };
export type Upload = { key: string; name: string; file?: Attached; error?: string };

/** Splits a stored user message into its text and the attachment lines the server appended (C-28). */
export function parseMessage(text: string): { body: string; files: Attached[] } {
  const files: Attached[] = [];
  const body = text.split("\n").filter((line) => {
    const m = manifest.exec(line.trim());
    if (m) files.push({ name: m[1], mediaType: m[2], size: Number(m[3]), id: m[4] });
    return !m;
  }).join("\n").trimEnd();
  return { body, files };
}

const size = (n: number) => (n < 1024 ? `${n} B` : n < 1048576 ? `${(n / 1024).toFixed(0)} KB` : `${(n / 1048576).toFixed(1)} MB`);

export function FileChip({ file, onRemove, busy, error }: { file: { name: string; mediaType?: string; size?: number; id?: string }; onRemove?: () => void; busy?: boolean; error?: string }) {
  const icon = busy ? <Loader2 size={14} className="animate-spin" /> : file.mediaType?.startsWith("image/") ? <ImageIcon size={14} /> : <FileText size={14} />;
  const label = <><span className="max-w-48 truncate">{file.name}</span>{file.size !== undefined && <span className="text-fg-subtle">{size(file.size)}</span>}</>;
  return (
    <span className={cx("inline-flex items-center gap-1.5 rounded-lg border px-2 py-1 text-xs", error ? "border-rose-300 text-danger" : "border-line bg-surface")} title={error ?? file.name}>
      {icon}
      {file.id ? <a className="inline-flex gap-1.5 hover:underline" href={`/files/${file.id}`} target="_blank" rel="noopener noreferrer">{label}</a> : label}
      {onRemove && <button className="text-fg-subtle hover:text-fg" onClick={onRemove} aria-label={t("Bỏ {name}", { name: file.name })}><X size={12} /></button>}
    </span>
  );
}

/** A user message: its text, then its attachments as download chips. */
export function UserText({ text }: { text: string }) {
  const { body, files } = parseMessage(text);
  return (
    <div className="ml-auto max-w-[85%] space-y-2">
      {body && <div className="whitespace-pre-wrap rounded-2xl bg-surface-2 px-4 py-2">{body}</div>}
      {files.length > 0 && <div className="flex flex-wrap justify-end gap-1.5">{files.map((f) => <FileChip key={f.id} file={f} />)}</div>}
    </div>
  );
}

/** Files picked in the composer, uploaded right away (FilesService.Upload, ≤ 25 MB each, ≤ 20 per message). */
export function useUploads(workspaceId: string) {
  const [uploads, setUploads] = useState<Upload[]>([]);
  const add = (files: FileList | File[]) => {
    for (const f of Array.from(files).slice(0, 20)) {
      const key = `${f.name}-${f.size}-${Math.random()}`;
      setUploads((u) => [...u, { key, name: f.name }]);
      const done = (patch: Partial<Upload>) => setUploads((u) => u.map((x) => (x.key === key ? { ...x, ...patch } : x)));
      if (f.size > 25 * 1024 * 1024) { done({ error: t("Lớn hơn 25 MB") }); continue; }
      void f.arrayBuffer()
        .then((buf) => api.files.upload({ workspaceId, name: f.name, mediaType: f.type, content: new Uint8Array(buf) }))
        .then((r) => done({ file: { id: r.file!.id, name: r.file!.name, mediaType: r.file!.mediaType, size: Number(r.file!.sizeBytes) } }))
        .catch((e) => done({ error: errorMessage(e) }));
    }
  };
  const remove = (key: string) => setUploads((u) => u.filter((x) => x.key !== key));
  const ready = uploads.filter((u) => u.file).map((u) => u.file!.id);
  const pending = uploads.some((u) => !u.file && !u.error);
  return { uploads, add, remove, ready, pending, clear: () => setUploads([]) };
}
