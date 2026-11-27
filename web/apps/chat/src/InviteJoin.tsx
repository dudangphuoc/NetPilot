import { useEffect, useRef, useState } from "react";
import { useQueryClient } from "@tanstack/react-query";
import { api, errorMessage } from "@copilot/client";
import { t as tr, useSession } from "@copilot/ui";

/** C-42: a signed-in user who opens an invite link (?invite=CODE) joins that workspace and Chat switches to it. */
export function InviteJoin() {
  const { setWorkspace } = useSession();
  const queries = useQueryClient();
  const [note, setNote] = useState<{ ok: boolean; text: string } | null>(null);
  const done = useRef(false);
  useEffect(() => {
    const url = new URL(location.href);
    const code = url.searchParams.get("invite");
    if (!code || done.current) return;
    done.current = true;
    url.searchParams.delete("invite");
    history.replaceState(null, "", url);
    void (async () => {
      try {
        const r = await api.identity.acceptInvite({ code });
        await queries.invalidateQueries({ queryKey: ["me"] });
        setWorkspace(r.workspaceId);
        setNote({ ok: true, text: tr("Bạn đã vào workspace {name}.", { name: r.workspaceName }) });
      } catch (e) { setNote({ ok: false, text: errorMessage(e) }); }
    })();
  }, [queries, setWorkspace]);
  if (!note) return null;
  return (
    <div className={`fixed left-1/2 top-4 z-50 -translate-x-1/2 rounded-lg px-4 py-2 text-sm shadow-xl ${note.ok ? "bg-surface text-fg" : "bg-rose-500/15 text-rose-600"}`} role="status">
      {note.text} <button className="ml-3 text-fg-muted hover:text-fg" onClick={() => setNote(null)}>✕</button>
    </div>
  );
}
