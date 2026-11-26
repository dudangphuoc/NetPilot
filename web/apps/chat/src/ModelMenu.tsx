import { useEffect, useRef, useState, type ReactNode } from "react";
import { useQuery } from "@tanstack/react-query";
import { Check, ChevronDown } from "lucide-react";
import { api, type ModelChoice } from "@copilot/client";
import { cx, t as tr, useWorkspaceId } from "@copilot/ui";

/** Chat models the user may pick (own, workspace and instance keys as the BYOK policy allows). */
export function useModels(): ModelChoice[] {
  const ws = useWorkspaceId();
  const q = useQuery({ queryKey: ["my-models", ws], queryFn: () => api.providers.listMyModels({ workspaceId: ws }), staleTime: 60_000 });
  return q.data?.models ?? [];
}

const OWNER: Record<string, string> = { user: "Key của tôi", workspace: "Workspace", instance: "Hệ thống" };

/** A small menu of models ("" = automatic: the tier's model). Opens upwards from the composer, downwards elsewhere. */
export function ModelMenu({ value, onPick, models, trigger, up, title }: {
  value?: string; onPick: (model: string) => void; models: ModelChoice[]; trigger: ReactNode; up?: boolean; title?: string;
}) {
  const [open, setOpen] = useState(false);
  const box = useRef<HTMLDivElement>(null);
  useEffect(() => {
    if (!open) return;
    const close = (e: MouseEvent) => { if (!box.current?.contains(e.target as Node)) setOpen(false); };
    const esc = (e: KeyboardEvent) => e.key === "Escape" && setOpen(false);
    document.addEventListener("mousedown", close);
    document.addEventListener("keydown", esc);
    return () => { document.removeEventListener("mousedown", close); document.removeEventListener("keydown", esc); };
  }, [open]);
  const pick = (m: string) => { setOpen(false); onPick(m); };
  return (
    <div className="relative" ref={box}>
      <button type="button" onClick={() => setOpen(!open)} aria-haspopup="menu" aria-expanded={open} title={title}>{trigger}</button>
      {open && (
        <div role="menu" className={cx("absolute z-40 w-72 rounded-xl border border-line bg-overlay p-1 text-sm shadow-xl", up ? "bottom-full mb-2 right-0" : "top-full mt-1 left-0")}>
          {title && <div className="px-2 pb-1 pt-1.5 text-[11px] font-semibold uppercase tracking-wide text-fg-subtle">{title}</div>}
          {value !== undefined && <Item active={value === ""} onClick={() => pick("")} label={tr("Tự động")} hint={tr("Model theo tier của chuyên gia")} />}
          {models.map((m) => <Item key={m.model} active={value === m.model} onClick={() => pick(m.model)} label={m.model}
            hint={`${m.tier} · ${tr(OWNER[m.owner] ?? m.owner)} · ${m.connection}`} mono />)}
          {models.length === 0 && <div className="px-2 py-2 text-xs text-fg-muted">{tr("Chưa có model nào — thêm key trong Key của tôi.")}</div>}
        </div>
      )}
    </div>
  );
}

function Item({ active, onClick, label, hint, mono }: { active: boolean; onClick: () => void; label: string; hint: string; mono?: boolean }) {
  return (
    <button role="menuitemradio" aria-checked={active} onClick={onClick} className="flex w-full items-start gap-2 rounded-lg px-2 py-1.5 text-left hover:bg-surface-2">
      <span className="mt-0.5 w-4 shrink-0">{active && <Check size={14} className="text-primary" />}</span>
      <span className="min-w-0">
        <span className={cx("block truncate", mono && "mono")}>{label}</span>
        <span className="block truncate text-xs text-fg-muted">{hint}</span>
      </span>
    </button>
  );
}

/** The composer's model chip: "Auto" or the picked model. */
export function ModelChip({ value }: { value: string }) {
  return (
    <span className="inline-flex items-center gap-1 rounded-full px-2 py-1 text-xs text-fg-muted hover:bg-surface-2 hover:text-fg">
      <span className={cx("max-w-40 truncate", value && "mono")}>{value || tr("Tự động")}</span><ChevronDown size={12} />
    </span>
  );
}
