import type { ReactNode } from "react";
import { Words } from "./Words";

export const chatHref = "/chat/";
export const taskHref = "/projects/";
export const signupHref = "/chat/?signup=1";

export function Head({ eyebrow, title, text, center }: { eyebrow: string; title: string; text?: string; center?: boolean }) {
  return (
    <div className={center ? "mx-auto mb-12 max-w-2xl text-center" : "mb-12 max-w-2xl"}>
      <div className="eyebrow" data-rise>{eyebrow}</div>
      <h2 className="heading mt-4 text-balance" data-words aria-label={title}><Words text={title} /></h2>
      {text && <p className="mt-4 text-fg-muted" data-rise>{text}</p>}
    </div>
  );
}

export function Card({ icon, title, children }: { icon: ReactNode; title: string; children: ReactNode }) {
  return (
    <div className="lcard p-6">
      <span className="text-accent">{icon}</span>
      <h3 className="mt-4 text-[15px] font-medium">{title}</h3>
      <p className="mt-2 text-sm leading-relaxed text-fg-muted">{children}</p>
    </div>
  );
}

export function Point({ icon, title, children }: { icon: ReactNode; title: string; children: ReactNode }) {
  return (
    <div className="flex gap-3.5">
      <span className="mt-0.5 grid size-8 shrink-0 place-items-center rounded-md border border-line bg-surface text-accent">{icon}</span>
      <div className="min-w-0">
        <h3 className="text-[15px] font-medium">{title}</h3>
        <p className="mt-1 text-sm leading-relaxed text-fg-muted">{children}</p>
      </div>
    </div>
  );
}
