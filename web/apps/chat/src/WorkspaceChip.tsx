import { ChevronDown, Globe } from "lucide-react";
import { useState } from "react";
import { t as tr, useSession } from "@copilot/ui";

/** Which workspace this Chat works in and its address (C-40: <slug>.<domain>, bare domain = main); other workspaces
 * of the user are one click away at their own address. */
export function WorkspaceChip() {
  const { me, workspace, setWorkspace } = useSession();
  const [open, setOpen] = useState(false);
  const url = (slug: string) => (me.baseDomain ? (slug === "main" ? `https://${me.baseDomain}` : `https://${slug}.${me.baseDomain}`) : "");
  const missing = me.hostWorkspace && me.baseDomain && workspace?.slug !== me.hostWorkspace;
  if (!workspace) return null;
  return (
    <div className="relative">
      <button className="flex w-full items-center gap-2 rounded-lg border border-line px-2.5 py-1.5 text-left text-xs hover:bg-surface-2" onClick={() => setOpen(!open)} aria-expanded={open}>
        <Globe size={14} className="shrink-0 text-fg-subtle" />
        <span className="min-w-0 flex-1">
          <span className="block truncate font-medium text-fg">{workspace.name}</span>
          <span className="block truncate text-fg-subtle">{url(workspace.slug).replace("https://", "") || workspace.slug}</span>
        </span>
        {me.workspaces.length > 1 && <ChevronDown size={14} className="shrink-0 text-fg-subtle" />}
      </button>
      {missing && <div className="mt-1 px-1 text-[11px] text-warning">{tr("Bạn chưa thuộc workspace {slug} — đang dùng {name}.", { slug: me.hostWorkspace, name: workspace.name })}</div>}
      {open && me.workspaces.length > 1 && (
        <div className="absolute inset-x-0 top-full z-20 mt-1 overflow-hidden rounded-lg border border-line bg-overlay shadow-xl">
          {me.workspaces.map((w) => {
            const href = url(w.slug);
            const pick = () => { setOpen(false); if (href && w.slug !== me.hostWorkspace) location.href = `${href}/chat/`; else setWorkspace(w.workspaceId); };
            return (
              <button key={w.workspaceId} onClick={pick} className="block w-full px-3 py-2 text-left text-xs hover:bg-surface-2">
                <span className="block font-medium">{w.name} <span className="text-fg-subtle">· {w.role}</span></span>
                <span className="block text-fg-subtle">{href.replace("https://", "") || w.slug}</span>
              </button>
            );
          })}
        </div>
      )}
    </div>
  );
}
