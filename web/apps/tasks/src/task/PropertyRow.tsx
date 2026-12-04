import type { ReactNode } from "react";
import { ErrorBox } from "@copilot/ui";

export const CONTROL = "input h-8 w-full min-w-0 py-0 text-sm leading-8";

export const PROPERTY_GRID = "grid grid-cols-[7.5rem_minmax(0,1fr)] items-start gap-x-3 gap-y-1.5";

export function PropertyRow({ label, error, children }: { label: string; error?: string | null; children: ReactNode }) {
  return (
    <>
      <div className="flex h-8 min-w-0 items-center text-xs font-medium text-fg-muted"><span className="truncate" title={label}>{label}</span></div>
      <div className="min-w-0">
        {children}
        {error && <div className="mt-1"><ErrorBox error={error} /></div>}
      </div>
    </>
  );
}
