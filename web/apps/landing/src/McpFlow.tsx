import { useLayoutEffect, useRef, useState } from "react";
import { Check, Loader2, ShieldCheck } from "lucide-react";
import { LogoMark, cx, t } from "@copilot/ui";
import { scene } from "./motion";

const clients = ["Claude Code", "Codex", "Antigravity"];

export function McpFlow() {
  const root = useRef<HTMLDivElement>(null);
  const [client, setClient] = useState(0);
  useLayoutEffect(() => (root.current ? scene(root.current, (tl) => {
    tl.from("[data-k=m-word]", { opacity: 0, duration: 0.12, stagger: 0.06 }, 0.3)
      .from("[data-k=m-call1]", { opacity: 0, x: -6, duration: 0.3 }, "+=0.4")
      .to("[data-k=m-spin1]", { opacity: 0, duration: 0.15 }, "+=0.7")
      .from("[data-k=m-check1]", { opacity: 0, scale: 0.5, duration: 0.2 }, "<")
      .from("[data-k=m-res1]", { opacity: 0, duration: 0.3 }, "<")
      .from("[data-k=m-call2]", { opacity: 0, x: -6, duration: 0.3 }, "+=0.5")
      .from("[data-k=m-wait]", { opacity: 0, duration: 0.3 }, "+=0.2")
      .fromTo("[data-k=m-wire]", { scaleY: 0 }, { scaleY: 1, transformOrigin: "50% 0", duration: 0.45, ease: "power1.inOut" }, "<")
      .fromTo("[data-k=m-dot]", { top: "0%", opacity: 1 }, { top: "100%", opacity: 0, duration: 0.6, ease: "power1.in" }, "<")
      .from("[data-k=m-card]", { opacity: 0.35, duration: 0.3 }, "<0.3")
      .from("[data-k=m-card-wait]", { opacity: 0, duration: 0.25 }, "<")
      .from("[data-k=m-card-actions]", { opacity: 0, duration: 0.25 }, "<")
      .to("[data-k=m-approve]", { scale: 0.92, duration: 0.12, yoyo: true, repeat: 1, ease: "power1.inOut" }, "+=1.1")
      .to("[data-k=m-card-wait]", { opacity: 0, duration: 0.2 }, "+=0.05")
      .from("[data-k=m-card-done]", { opacity: 0, duration: 0.25 }, "<")
      .to("[data-k=m-card-actions]", { opacity: 0.35, duration: 0.25 }, "<")
      .fromTo("[data-k=m-dot]", { top: "100%", opacity: 1 }, { top: "0%", opacity: 0, duration: 0.6, ease: "power1.in", immediateRender: false }, "<")
      .to("[data-k=m-spin2]", { opacity: 0, duration: 0.15 }, "+=0.3")
      .from("[data-k=m-check2]", { opacity: 0, scale: 0.5, duration: 0.2 }, "<")
      .to("[data-k=m-wait]", { opacity: 0, duration: 0.2 }, "<")
      .from("[data-k=m-res2]", { opacity: 0, duration: 0.3 }, "<")
      .from("[data-k=m-answer]", { opacity: 0, y: 4, duration: 0.4 }, "+=0.4")
      .from("[data-k=m-audit]", { opacity: 0, duration: 0.4 }, "<0.2");
  }, () => setClient((c) => (c + 1) % clients.length)) : undefined), []);

  const name = clients[client];
  return (
    <div ref={root} aria-hidden className="min-w-0">
      <div className="demo-window overflow-hidden">
        <div className="flex h-10 items-center gap-1 border-b border-line px-3">
          <span className="mr-2 hidden gap-1.5 sm:flex"><span className="size-2.5 rounded-full bg-line" /><span className="size-2.5 rounded-full bg-line" /><span className="size-2.5 rounded-full bg-line" /></span>
          {clients.map((c, i) => (
            <span key={c} className={cx("whitespace-nowrap rounded-[4px] px-2 py-1 text-[11px] font-medium transition-colors duration-300", i === client ? "bg-surface-2 text-fg" : "text-fg-subtle")}>{c}</span>
          ))}
        </div>
        <div data-stage className="h-[14.5rem] space-y-2.5 overflow-hidden p-4 font-mono text-[11.5px] leading-relaxed text-fg-muted">
          <p className="text-fg"><span className="mr-2 text-accent">&gt;</span>
            {t("Tra quy trình đóng ticket rồi đóng T-12.").split(" ").map((w, i) => <span key={i} data-k="m-word">{w} </span>)}
          </p>
          <Call k="1" tool="knowledge_search" args={t("query: \"đóng ticket\"")} />
          <p data-k="m-res1" className="truncate pl-5 text-fg-subtle">└ {t("2 đoạn · Quy trình hỗ trợ, mục 3")}</p>
          <Call k="2" tool="ticket_close" args={"id: \"T-12\""} />
          <div className="relative h-5">
            <p data-k="m-wait" className="absolute inset-0 truncate pl-5 text-warning">└ {t("Chờ duyệt trong Copilot Chat…")}</p>
            <p data-k="m-res2" className="absolute inset-0 truncate pl-5 text-fg-subtle">└ {t("Đã duyệt · T-12 đã đóng")}</p>
          </div>
          <p data-k="m-answer" className="font-sans text-[13px] text-fg"><span className="mr-2 text-accent">●</span>{t("Xong — T-12 đã đóng sau khi bạn duyệt.")}</p>
        </div>
      </div>
      <div className="relative mx-auto h-8 w-px">
        <div data-k="m-wire" className="absolute inset-0 bg-line" />
        <span data-k="m-dot" className="absolute left-1/2 size-1.5 -translate-x-1/2 -translate-y-1/2 rounded-full bg-accent" />
      </div>
      <div data-k="m-card" className="lcard p-3.5">
        <div className="flex items-center gap-2 text-xs">
          <LogoMark size={15} />
          <span className="font-medium text-fg">Copilot Chat</span>
          <span className="ml-auto truncate text-[11px] text-fg-subtle">MCP · {name}</span>
        </div>
        <div data-stage>
          <div className="relative mt-2.5 h-4 text-xs font-medium">
            <span data-k="m-card-wait" className="absolute inset-0 flex items-center gap-1.5 text-warning"><ShieldCheck size={13} />{t("Cần bạn duyệt")}</span>
            <span data-k="m-card-done" className="absolute inset-0 flex items-center gap-1.5 text-success"><ShieldCheck size={13} />{t("Bạn đã duyệt")}</span>
          </div>
          <div className="mt-1.5 truncate font-mono text-[11px] text-fg-muted"><span className="text-fg">ticket_close</span> · id: "T-12"</div>
          <div className="mt-2.5 flex flex-wrap items-center gap-1.5">
            <span data-k="m-card-actions" className="flex gap-1.5">
              <span className="inline-flex h-6 items-center rounded-[4px] border border-line px-2 text-[11px] text-fg-muted">{t("Từ chối")}</span>
              <span data-k="m-approve" className="inline-flex h-6 items-center gap-1 rounded-[4px] bg-invert px-2 text-[11px] font-medium text-invert-fg"><Check size={11} />{t("Phê duyệt")}</span>
            </span>
            <span data-k="m-audit" className="ml-auto text-[11px] text-fg-subtle">{t("Đã ghi vào nhật ký kiểm toán")}</span>
          </div>
        </div>
      </div>
    </div>
  );
}

function Call({ k, tool, args }: { k: string; tool: string; args: string }) {
  return (
    <div data-k={`m-call${k}`} className="flex min-w-0 items-center gap-2">
      <span className="relative size-3 shrink-0">
        <Loader2 data-k={`m-spin${k}`} size={12} className="spin absolute inset-0 text-fg-subtle" />
        <Check data-k={`m-check${k}`} size={12} className="absolute inset-0 text-success" />
      </span>
      <span className="shrink-0 text-fg">copilot · {tool}</span>
      <span className="truncate text-fg-subtle">{args}</span>
    </div>
  );
}
