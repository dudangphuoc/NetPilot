import { useLayoutEffect, useRef, type ReactNode } from "react";
import { ArrowUp, Check, FileText, ShieldCheck } from "lucide-react";
import { t } from "@copilot/ui";
import { scene } from "./motion";

const email = "lan@example.com";
const trace = [{ name: "model_call", ms: "0.9 s", w: "38%" }, { name: "ticket_close", ms: "0.3 s", w: "16%" }, { name: "model_call", ms: "1.2 s", w: "46%" }];

export function StepCards() {
  const root = useRef<HTMLDivElement>(null);
  useLayoutEffect(() => (root.current ? scene(root.current, (tl) => {
    tl.from("[data-k=s1-char]", { opacity: 0, duration: 0.01, stagger: 0.06 }, 0.3)
      .to("[data-k=s1-btn]", { scale: 0.95, duration: 0.12, yoyo: true, repeat: 1, ease: "power1.inOut" }, "+=0.25")
      .from("[data-k=s1-done]", { y: 10, opacity: 0, duration: 0.45 }, "+=0.1")
      .from("[data-k=s2-drop]", { opacity: 0, duration: 0.2 }, "+=0.5")
      .from("[data-k=s2-file]", { y: -22, opacity: 0, duration: 0.5, ease: "back.out(1.6)" }, "<0.1")
      .to("[data-k=s2-drop]", { opacity: 0, duration: 0.3 }, "<0.35")
      .from("[data-k=s2-word]", { opacity: 0, duration: 0.15, stagger: 0.07 }, "+=0.1")
      .to("[data-k=s2-model-a]", { yPercent: -100, opacity: 0, duration: 0.35 }, "+=0.3")
      .from("[data-k=s2-model-b]", { yPercent: 100, opacity: 0, duration: 0.35 }, "<")
      .from("[data-k=s2-send]", { opacity: 0.35, duration: 0.3 }, "+=0.2")
      .from("[data-k=s3-card]", { y: 10, opacity: 0, duration: 0.45 }, "+=0.5")
      .to("[data-k=s3-ok]", { scale: 0.92, duration: 0.12, yoyo: true, repeat: 1, ease: "power1.inOut" }, "+=0.7")
      .to("[data-k=s3-wait]", { opacity: 0, duration: 0.2 }, "+=0.05")
      .from("[data-k=s3-done]", { opacity: 0, duration: 0.25 }, "<")
      .to("[data-k=s3-actions]", { opacity: 0.35, duration: 0.25 }, "<")
      .from("[data-k=s3-row]", { opacity: 0, duration: 0.25, stagger: 0.3 }, "+=0.1")
      .from("[data-k=s3-bar]", { scaleX: 0, transformOrigin: "0 50%", duration: 0.45, stagger: 0.3 }, "<");
  }) : undefined), []);

  const steps: { n: string; title: string; text: string; art: ReactNode }[] = [
    { n: "01", title: t("Tạo tài khoản"), text: t("Đăng ký bằng email; bạn có ngay một workspace riêng."), art: <SignUp /> },
    { n: "02", title: t("Hỏi và đính kèm"), text: t("Gõ câu hỏi, thả file vào; chọn model nếu muốn."), art: <Ask /> },
    { n: "03", title: t("Duyệt và theo dõi"), text: t("Duyệt các hành động quan trọng, xem lại từng bước khi cần."), art: <Approve /> },
  ];
  return (
    <div ref={root} className="relative">
      <div className="absolute inset-x-0 top-0 hidden h-px bg-line md:block"><div className="h-full bg-accent" data-line /></div>
      <div className="grid gap-10 md:grid-cols-3 md:gap-6 lg:gap-10" data-stagger>
        {steps.map((s) => (
          <div key={s.n} className="md:pt-8">
            <div aria-hidden className="relative h-52 overflow-hidden rounded-lg border border-line bg-surface p-4">
              <div data-stage className="h-full">{s.art}</div>
            </div>
            <span className="mt-6 block font-mono text-xs text-accent">{s.n}</span>
            <h3 className="mt-3 text-lg font-medium">{s.title}</h3>
            <p className="mt-2 text-sm text-fg-muted">{s.text}</p>
          </div>
        ))}
      </div>
    </div>
  );
}

function SignUp() {
  return (
    <div className="flex h-full flex-col gap-2.5">
      <div className="text-[11px] text-fg-subtle">Email</div>
      <div className="flex h-8 shrink-0 items-center rounded-[5px] border border-line bg-bg/60 px-2.5 font-mono text-xs text-fg">
        {email.split("").map((c, i) => <span key={i} data-k="s1-char">{c}</span>)}
        <span className="caret" />
      </div>
      <div data-k="s1-btn" className="flex h-8 shrink-0 items-center justify-center rounded-[5px] bg-invert text-xs font-medium text-invert-fg">{t("Tạo tài khoản")}</div>
      <div data-k="s1-done" className="mt-auto flex min-w-0 items-center gap-2 rounded-[5px] border border-line bg-bg/60 px-2.5 py-2 text-xs">
        <span className="grid size-5 shrink-0 place-items-center rounded-[4px] bg-primary/15 text-accent"><Check size={12} /></span>
        <span className="truncate text-fg">{t("Workspace riêng của bạn")}</span>
        <span className="ml-auto shrink-0 text-[11px] text-success">{t("sẵn sàng")}</span>
      </div>
    </div>
  );
}

function Ask() {
  return (
    <div className="relative flex h-full flex-col rounded-md border border-line bg-bg/60 p-2.5">
      <div data-k="s2-drop" className="pointer-events-none absolute -inset-px rounded-md border border-dashed border-accent bg-primary/5" />
      <div data-k="s2-file" className="flex w-fit max-w-full items-center gap-2 rounded-[5px] border border-line bg-surface px-2 py-1.5 text-[11px]">
        <FileText size={13} className="shrink-0 text-accent" />
        <span className="truncate text-fg">bao-cao-q3.pdf</span>
        <span className="shrink-0 text-fg-subtle">1.2 MB</span>
      </div>
      <p className="mt-3 text-[13px] leading-snug text-fg">
        {t("Tóm tắt ba rủi ro chính trong báo cáo này.").split(" ").map((w, i) => <span key={i} data-k="s2-word">{w} </span>)}
      </p>
      <div className="mt-auto flex items-center gap-2">
        <span className="relative h-6 w-32 overflow-hidden rounded-[4px] border border-line text-[11px] text-fg-muted">
          <span data-k="s2-model-a" className="absolute inset-0 flex items-center truncate px-2">{t("Model mặc định")}</span>
          <span data-k="s2-model-b" className="absolute inset-0 flex items-center gap-1 px-2 text-fg"><span className="size-1.5 rounded-full bg-accent" />DeepSeek</span>
        </span>
        <span data-k="s2-send" className="ml-auto grid size-7 place-items-center rounded-[5px] bg-invert text-invert-fg"><ArrowUp size={14} /></span>
      </div>
    </div>
  );
}

function Approve() {
  return (
    <div className="flex h-full flex-col gap-3">
      <div data-k="s3-card" className="rounded-md border border-line bg-bg/60 p-2.5">
        <div className="relative h-4 text-xs font-medium">
          <span data-k="s3-wait" className="absolute inset-0 flex items-center gap-1.5 text-warning"><ShieldCheck size={13} />{t("Cần bạn duyệt")}</span>
          <span data-k="s3-done" className="absolute inset-0 flex items-center gap-1.5 text-success"><ShieldCheck size={13} />{t("Bạn đã duyệt")}</span>
        </div>
        <div className="mt-1.5 truncate font-mono text-[11px] text-fg-muted"><span className="text-fg">ticket_close</span> · id: "T-12"</div>
        <div data-k="s3-actions" className="mt-2.5 flex gap-1.5">
          <span className="inline-flex h-6 items-center rounded-[4px] border border-line px-2 text-[11px] text-fg-muted">{t("Từ chối")}</span>
          <span data-k="s3-ok" className="inline-flex h-6 items-center gap-1 rounded-[4px] bg-invert px-2 text-[11px] font-medium text-invert-fg"><Check size={11} />{t("Phê duyệt")}</span>
        </div>
      </div>
      <div className="space-y-1.5">
        {trace.map((s, i) => (
          <div key={i} data-k="s3-row">
            <div className="flex justify-between font-mono text-[10px] text-fg-muted"><span>{s.name}</span><span className="text-fg-subtle">{s.ms}</span></div>
            <div className="mt-0.5 h-1 overflow-hidden rounded-full bg-surface-2">
              <div data-k="s3-bar" className="h-full rounded-full bg-accent" style={{ marginLeft: i === 0 ? 0 : i === 1 ? "38%" : "54%", width: s.w }} />
            </div>
          </div>
        ))}
      </div>
    </div>
  );
}
