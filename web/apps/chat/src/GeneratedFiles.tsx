import { Download, FileText } from "lucide-react";
import { t as tr } from "@copilot/ui";
import type { ActivityTool } from "./Activity";

type Generated = { id: string; name: string; size: number };

const IMAGE = /\.(png|jpe?g|gif|webp|svg)$/i;

/** Files the turn's tools created ({"files":[{file_id,name,size_bytes}]} in a tool result), whatever link the model
 * wrote in its answer. */
export function filesOf(tools: ActivityTool[]): Generated[] {
  const seen = new Map<string, Generated>();
  for (const t of tools) {
    if (!t.result || t.isError) continue;
    try {
      const parsed = JSON.parse(t.result) as { files?: { file_id?: string; name?: string; size_bytes?: number }[] };
      for (const f of parsed.files ?? [])
        if (f.file_id && !seen.has(f.file_id)) seen.set(f.file_id, { id: f.file_id, name: f.name ?? f.file_id, size: f.size_bytes ?? 0 });
    } catch { /* not JSON: no files */ }
  }
  return [...seen.values()];
}

const size = (n: number) => (n < 1024 ? `${n} B` : n < 1048576 ? `${(n / 1024).toFixed(0)} KB` : `${(n / 1048576).toFixed(1)} MB`);

/** Download cards for generated files, images with a preview (like attachments in Claude's answers). */
export function GeneratedFiles({ tools }: { tools: ActivityTool[] }) {
  const files = filesOf(tools);
  if (files.length === 0) return null;
  return (
    <div className="mt-3">
      <div className="mb-1.5 text-[11px] font-medium uppercase tracking-wide text-fg-subtle">{tr("Tệp đã tạo")}</div>
      <div className="flex flex-wrap gap-2">
        {files.map((f) => (
          <a key={f.id} href={`/files/${f.id}`} download={f.name} target="_blank" rel="noopener noreferrer"
            className="group flex w-56 flex-col overflow-hidden rounded-xl border border-line bg-surface hover:border-primary">
            {IMAGE.test(f.name) && <img src={`/files/${f.id}`} alt={f.name} loading="lazy" className="h-32 w-full border-b border-line bg-surface-2 object-contain" />}
            <span className="flex items-center gap-2 px-3 py-2 text-xs">
              <FileText size={16} className="shrink-0 text-fg-muted" />
              <span className="min-w-0 flex-1">
                <span className="block truncate font-medium" title={f.name}>{f.name}</span>
                {f.size > 0 && <span className="text-fg-subtle">{size(f.size)}</span>}
              </span>
              <Download size={14} className="shrink-0 text-fg-subtle group-hover:text-primary" aria-label={tr("Tải xuống")} />
            </span>
          </a>
        ))}
      </div>
    </div>
  );
}
