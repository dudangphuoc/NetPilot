import type { ReactNode } from "react";
import { ErrorBox } from "@copilot/ui";

export const CONTROL = "input h-8 w-full min-w-0 py-0 text-sm leading-8";

export const PROPERTY_GRID = "grid grid-cols-[7.5rem_minmax(0,1fr)] items-start gap-x-3 gap-y-0";

export const VALUE_TEXT = "flex h-8 min-w-0 items-center border border-transparent pl-3 text-sm";

export function PropertyRow({ label, error, children }: { label: string; error?: string | null; children: ReactNode }) {
  return (
    <>
      <div data-pc="label" className="flex h-9 min-w-0 items-center text-xs font-medium text-fg-muted"><span className="truncate" title={label}>{label}</span></div>
      <div data-pc="value" className="flex min-h-9 min-w-0 flex-col justify-center">
        {children}
        {error && <div className="mb-1"><ErrorBox error={error} /></div>}
      </div>
    </>
  );
}
