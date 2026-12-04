import type { ReactNode } from "react";
import { Info } from "lucide-react";

export function InfoTip({ label, children, align = "left" }: { label: string; children: ReactNode; align?: "left" | "right" }) {
  return (
    <span className="group relative inline-flex shrink-0 align-middle">
      <button type="button" className="rounded p-0.5 text-fg-subtle hover:text-fg focus:text-fg" aria-label={label}><Info size={14} /></button>
      <span role="tooltip" className={`pointer-events-none absolute top-full z-50 mt-1 hidden w-72 whitespace-normal rounded-md border border-line bg-surface p-2 text-left text-xs font-normal text-fg-muted shadow-lg group-focus-within:block group-hover:block ${align === "right" ? "right-0" : "left-0"}`}>{children}</span>
    </span>
  );
}
