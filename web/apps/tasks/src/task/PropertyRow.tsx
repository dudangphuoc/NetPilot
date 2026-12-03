import type { ReactNode } from "react";
import { ErrorBox } from "@copilot/ui";

export const CONTROL = "input h-8 w-full min-w-0 py-0 text-sm";

export function PropertyRow({ label, error, children }: { label: string; error?: string | null; children: ReactNode }) {
  return (
    <>
      <div className="flex min-h-8 items-center text-xs font-medium text-fg-muted">{label}</div>
      <div className="min-w-0">
        {children}
        {error && <div className="mt-1"><ErrorBox error={error} /></div>}
      </div>
    </>
  );
}
