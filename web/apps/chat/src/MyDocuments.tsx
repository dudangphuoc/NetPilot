import { useRef, useState } from "react";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { FileText, Library, Trash2, Upload } from "lucide-react";
import { api, errorMessage } from "@copilot/client";
import { ErrorBox, RelTime, Sheet, t as tr, useWorkspaceId } from "@copilot/ui";

const state = (s: string) => (s === "queued" ? tr("Đang chờ") : s === "processing" ? tr("Đang xử lý") : s === "ready" ? tr("Sẵn sàng") : s === "failed" ? tr("Lỗi") : s);

/** C-41: the user's private documents in this workspace — the assistant searches them in every chat of this user,
 * nobody else sees them (unlike a chat attachment, which belongs to one conversation). */
export function MyDocuments({ onClose }: { onClose: () => void }) {
  const ws = useWorkspaceId();
  const queries = useQueryClient();
  const picker = useRef<HTMLInputElement>(null);
  const [error, setError] = useState<string | null>(null);
  const list = useQuery({
    queryKey: ["my-docs", ws], queryFn: () => api.knowledge.listSources({ workspaceId: ws, scope: "private", mine: true, limit: 200 }),
    refetchInterval: (q) => (q.state.data?.sources.some((s) => s.status === "queued" || s.status === "processing") ? 2000 : false),
  });
  const remove = useMutation({ mutationFn: (id: string) => api.knowledge.deleteSource({ workspaceId: ws, sourceId: id }), onSettled: () => queries.invalidateQueries({ queryKey: ["my-docs"] }) });
  const upload = async (files: FileList) => {
    setError(null);
    for (const f of Array.from(files)) {
      try {
        const r = await api.files.upload({ workspaceId: ws, name: f.name, mediaType: f.type, content: new Uint8Array(await f.arrayBuffer()) });
        await api.knowledge.addSource({ workspaceId: ws, fileId: r.file!.id, private: true });
      } catch (e) { setError(`${f.name}: ${errorMessage(e)}`); }
    }
    void queries.invalidateQueries({ queryKey: ["my-docs"] });
  };
  const docs = list.data?.sources ?? [];
  return (
    <Sheet title={tr("Tài liệu của tôi")} subtitle={tr("Riêng tư — chỉ bạn và trợ lý của bạn đọc được")} onClose={onClose}
      footer={<>
        <input ref={picker} type="file" multiple hidden onChange={(e) => { if (e.target.files) void upload(e.target.files); e.target.value = ""; }} />
        <button className="btn-primary" onClick={() => picker.current?.click()}><Upload size={14} /> {tr("Thêm tài liệu")}</button>
      </>}>
      <div className="space-y-3">
        <p className="text-sm text-fg-muted">{tr("Trợ lý tra cứu các tài liệu này trong mọi cuộc trò chuyện của bạn ở workspace này. Muốn cả nhóm dùng chung thì nhờ quản trị viên nạp vào tri thức của workspace.")}</p>
        <ErrorBox error={error ?? (list.error ? errorMessage(list.error) : remove.error ? errorMessage(remove.error) : null)} />
        {docs.length === 0 && !list.isLoading ? (
          <div className="grid place-items-center gap-2 rounded-xl border border-dashed border-line py-10 text-center text-sm text-fg-subtle">
            <Library size={22} />{tr("Chưa có tài liệu riêng. PDF, Word, Excel, CSV, Markdown hoặc text.")}
          </div>
        ) : (
          <ul className="divide-y divide-line rounded-xl border border-line">
            {docs.map((d) => (
              <li key={d.id} className="flex items-center gap-3 px-3 py-2.5">
                <FileText size={16} className="shrink-0 text-fg-subtle" />
                <div className="min-w-0 flex-1">
                  <div className="truncate text-sm">{d.name}</div>
                  <div className="text-xs text-fg-subtle">{state(d.status)} · <RelTime at={d.createdAt} />{d.error && <span className="text-danger"> · {d.error}</span>}</div>
                </div>
                <button className="rounded-lg p-1.5 text-fg-muted hover:bg-surface-2 hover:text-danger" aria-label={tr("Xoá")}
                  onClick={() => confirm(tr("Xoá {name}?", { name: d.name })) && remove.mutate(d.id)}><Trash2 size={14} /></button>
              </li>
            ))}
          </ul>
        )}
      </div>
    </Sheet>
  );
}
