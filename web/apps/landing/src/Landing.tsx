import { useLayoutEffect, useRef } from "react";
import { Activity, ArrowRight, BookOpen, Bot, Check, ChevronDown, FileText, GitBranch, KeyRound, Library, MessageSquare, Plug, ShieldCheck, Sparkles, Terminal, Workflow } from "lucide-react";
import { t } from "@copilot/ui";
import { Footer, Nav } from "./Chrome";
import { animate, countUp, pointerGlow } from "./motion";
import { Status } from "./Status";
import { Words } from "./Words";

const works = ["Ollama", "DeepSeek", "OpenAI", "Anthropic", "Gemini", "OpenRouter", "GitHub Copilot", "Claude Code", "Codex", "Antigravity", "PostgreSQL", "pgvector"];

/** Product page at "/" (C-38): motion with GSAP (motion.ts), live status, the Chat guide and the way in. Remounted on
 * language change so the word-split headings and scroll triggers are rebuilt. */
export function Landing() {
  const root = useRef<HTMLDivElement>(null);
  useLayoutEffect(() => {
    if (!root.current) return;
    const stop = [animate(root.current), pointerGlow(root.current)];
    return () => stop.forEach((s) => s());
  }, []);
  return (
    <div ref={root} className="landing min-h-full overflow-x-clip">
      <Nav />
      <Hero />
      <WorksWith />
      <Values />
      <Numbers />
      <Statements />
      <Features />
      <section id="status" className="mx-auto max-w-6xl scroll-mt-24 px-4 py-24">
        <Head tag={t("Trực tiếp")} title={t("Nhìn vào hệ thống ngay lúc này")} text={t("Một lát cắt nhỏ của Admin Dashboard: sức khoẻ hệ thống đo trực tiếp mỗi phút. Không có tên, không có nội dung hội thoại.")} />
        <Status />
      </section>
      <Steps />
      <Mcp />
      <GuideTeaser />
      <Faq />
      <FinalCta />
      <Footer />
    </div>
  );
}

function Head({ tag, title, text }: { tag: string; title: string; text?: string }) {
  return (
    <div className="mx-auto mb-12 max-w-2xl text-center">
      <span className="tag" data-rise>{tag}</span>
      <h2 className="mt-5 text-3xl font-medium tracking-tight sm:text-5xl" data-scrub-words aria-label={title}><Words text={title} /></h2>
      {text && <p className="mt-4 text-fg-muted" data-rise>{text}</p>}
    </div>
  );
}

function Hero() {
  return (
    <section className="relative overflow-hidden pt-36">
      <div className="dots pointer-events-none absolute inset-0" />
      <div className="orb orb-a -top-40 left-1/2 h-[28rem] w-[56rem] -translate-x-1/2 opacity-70" />
      <div className="orb orb-b right-[8%] top-40 h-64 w-64 opacity-40" />
      <div className="relative mx-auto max-w-4xl px-4 text-center">
        <span className="tag" data-intro-fade><Sparkles size={12} className="text-primary" /> {t("Nền tảng agent AI tự host")}</span>
        <h1 className="mt-6 text-[2.6rem] font-medium leading-[1.05] tracking-tight sm:text-6xl lg:text-7xl" data-intro aria-label={`${t("Trợ lý AI cho đội của bạn")} ${t("có quy tắc, có dấu vết.")}`}>
          <Words text={t("Trợ lý AI cho đội của bạn")} />
          <br />
          <Words text={t("có quy tắc, có dấu vết.")} className="gradient-text" />
        </h1>
        <p className="mx-auto mt-6 max-w-2xl text-lg text-fg-muted" data-intro-fade>
          {t("Chat với tài liệu nội bộ, để trợ lý dùng công cụ thay bạn — mọi hành động quan trọng đều chờ người duyệt, mọi bước đều xem lại được. Chạy trên hạ tầng của bạn, với model bạn chọn.")}
        </p>
        <div className="mt-9 flex flex-wrap justify-center gap-3" data-intro-fade>
          <a href="/chat/" className="pill pill-primary">{t("Bắt đầu chat")} <ArrowRight size={16} /></a>
          <a href="/chat/?signup=1" className="pill pill-ghost">{t("Tạo tài khoản")}</a>
        </div>
        <ul className="mt-7 flex flex-wrap justify-center gap-x-6 gap-y-2 text-sm text-fg-muted" data-intro-fade>
          {[t("Dữ liệu ở lại máy chủ của bạn"), t("Dùng key hoặc gói của riêng bạn"), t("Tiếng Việt & English")].map((x) => (
            <li key={x} className="flex items-center gap-1.5"><Check size={14} className="text-emerald-400" />{x}</li>
          ))}
        </ul>
      </div>
      <div className="frame relative mx-auto mt-16 max-w-6xl px-4 pb-8">
        <div data-tilt><AppPreview /></div>
      </div>
    </section>
  );
}

/** A drawn (not screenshot) Copilot window: conversations, a cited answer with a tool call and an approval card, and
 * the run's trace — the three things the product is about. */
function AppPreview() {
  const trace: [string, string, number, number][] = [["agent.run", "4,2 s", 0, 100], ["model_call", "1,1 s", 0, 28], ["knowledge_search", "0,6 s", 28, 15], ["model_call", "2,3 s", 44, 54], ["governance", "2 ms", 97, 3]];
  return (
    <div className="lcard overflow-hidden shadow-[0_40px_120px_-30px_rgb(139_92_246/.55)]">
      <div className="flex items-center gap-2 border-b border-line px-4 py-3">
        <span className="size-3 rounded-full bg-rose-500/70" /><span className="size-3 rounded-full bg-amber-500/70" /><span className="size-3 rounded-full bg-emerald-500/70" />
        <span className="ml-3 text-xs text-fg-subtle">copilot · chat</span>
      </div>
      <div className="grid text-left text-sm md:grid-cols-[13rem_1fr_15rem]">
        <aside className="hidden border-r border-line p-3 md:block">
          <div className="mb-3 flex items-center gap-2 rounded-lg bg-surface-2 px-3 py-2 text-xs"><MessageSquare size={14} /> {t("Cuộc trò chuyện mới")}</div>
          {[t("Công tác phí Nhật Bản"), t("Báo cáo doanh thu Q3"), t("Đọc hợp đồng thuê")].map((x, i) => (
            <div key={x} className={`truncate rounded-lg px-3 py-2 text-xs ${i === 0 ? "bg-primary/15 text-fg" : "text-fg-muted"}`}>{x}</div>
          ))}
        </aside>
        <div className="space-y-4 p-5">
          <div className="ml-auto w-fit max-w-[85%] rounded-xl bg-gradient-to-b from-violet-500 to-violet-700 px-4 py-2 text-white">{t("Công tác Nhật 5 ngày được phụ cấp bao nhiêu? Ai duyệt?")}</div>
          <div className="flex items-center gap-2 text-xs text-fg-muted"><Library size={14} /> {t("Đã dùng")} <code className="rounded bg-surface-2 px-1.5 py-0.5">knowledge_search</code> · 0,6 s</div>
          <div className="max-w-[92%] space-y-2 rounded-xl bg-surface-2 px-4 py-3">
            <p>{t("300 USD (60 USD/ngày × 5 ngày), khách sạn tính riêng; chuyến đi cần Giám đốc duyệt.")}</p>
            <span className="inline-flex items-center gap-1 rounded-md border border-line px-2 py-0.5 text-xs text-fg-muted"><FileText size={12} /> [1] {t("Quy chế công tác phí")}</span>
          </div>
          <div className="rounded-xl border border-amber-500/40 bg-amber-500/10 p-3">
            <div className="flex items-center gap-2 text-xs font-medium text-amber-400"><ShieldCheck size={14} /> {t("Cần bạn duyệt")}</div>
            <div className="mt-1 font-mono text-xs text-fg-muted">ticket_close · id="T-12"</div>
            <div className="mt-2 flex gap-2 text-xs">
              <span className="rounded-md border border-line px-3 py-1">{t("Từ chối")}</span>
              <span className="rounded-md bg-primary px-3 py-1 text-white">{t("Phê duyệt")}</span>
            </div>
          </div>
        </div>
        <aside className="hidden border-l border-line p-4 md:block">
          <div className="mb-3 flex items-center gap-2 text-xs font-medium"><Activity size={14} className="text-primary" /> Trace</div>
          {trace.map(([n, d, from, width], i) => (
            <div key={i} className="mb-2">
              <div className="flex justify-between text-[11px] text-fg-muted"><span className="font-mono">{n}</span><span>{d}</span></div>
              <div className="mt-1 h-1.5 rounded-full bg-surface-2"><div className="h-full rounded-full bg-gradient-to-r from-violet-600 to-fuchsia-400" style={{ width: `${width}%`, marginLeft: `${from}%` }} /></div>
            </div>
          ))}
          <div className="mt-4 rounded-lg bg-surface-2 p-2 text-[11px] text-fg-muted">{t("Chi phí")} <span className="float-right text-fg">$0.0021</span></div>
        </aside>
      </div>
    </div>
  );
}

function WorksWith() {
  return (
    <section className="py-12">
      <div className="mb-6 flex items-center justify-center gap-4 px-4 text-center text-sm text-fg-muted" data-rise>
        <span className="hidden h-px w-16 bg-gradient-to-r from-transparent to-violet-500 sm:block" />
        {t("Chạy với model và công cụ bạn đang dùng")}
        <span className="hidden h-px w-16 bg-gradient-to-l from-transparent to-violet-500 sm:block" />
      </div>
      <div className="marquee overflow-hidden">
        <div className="flex w-max gap-3" data-marquee>
          {[...works, ...works].map((w, i) => (
            <span key={i} className="whitespace-nowrap rounded-lg border border-line bg-surface/60 px-5 py-2 text-sm text-fg-muted">{w}</span>
          ))}
        </div>
      </div>
    </section>
  );
}

function Values() {
  const items = [
    { icon: <KeyRound size={20} />, title: t("Dữ liệu ở lại với bạn"), text: t("Hội thoại, file và kho tri thức nằm trong cơ sở dữ liệu của tổ chức. Model chạy nội bộ hoặc qua key bạn chọn.") },
    { icon: <ShieldCheck size={20} />, title: t("Mọi hành động có quy tắc"), text: t("Công cụ có tác động phải được người duyệt; quy tắc theo workspace, có công tắc dừng khẩn cấp và nhật ký kiểm toán.") },
    { icon: <GitBranch size={20} />, title: t("Thấy được từng bước"), text: t("Mỗi lượt chạy lưu đủ: model, công cụ, tham số, kết quả, thời gian và chi phí — xem lại, chạy lại, chấm điểm.") },
  ];
  return (
    <section className="mx-auto max-w-6xl px-4 py-24">
      <Head tag={t("Vì sao Copilot")} title={t("AI hữu ích mà không mất kiểm soát")} />
      <div className="grid gap-4 md:grid-cols-3" data-stagger>
        {items.map((x) => (
          <div key={x.title} className="lcard lcard-glow p-7">
            <div className="grid size-11 place-items-center rounded-xl bg-primary/15 text-primary shadow-[0_0_24px_rgb(139_92_246/.25)]">{x.icon}</div>
            <h3 className="mt-5 text-lg font-medium">{x.title}</h3>
            <p className="mt-2 text-sm leading-relaxed text-fg-muted">{x.text}</p>
          </div>
        ))}
      </div>
    </section>
  );
}

/** Big numbers that are facts about the product (counted in the code base / CI), not usage figures. */
function Numbers() {
  const items = [
    { n: 13, suffix: "", label: t("công cụ có sẵn cho trợ lý") },
    { n: 7, suffix: "+", label: t("nhà cung cấp model, và mọi API tương thích OpenAI") },
    { n: 4, suffix: "", label: t("app dùng Copilot qua MCP") },
    { n: 130, suffix: "", label: t("kịch bản kiểm thử tự động mỗi bản phát hành") },
  ];
  return (
    <section className="mx-auto max-w-6xl px-4 py-16">
      <div className="grid grid-cols-2 gap-x-6 gap-y-12 lg:grid-cols-4" data-stagger>
        {items.map((x) => (
          <div key={x.label} className="text-center">
            <div className="gradient-text text-5xl font-medium tabular-nums tracking-tight sm:text-7xl"><Count value={x.n} />{x.suffix}</div>
            <p className="mx-auto mt-3 max-w-[14rem] text-sm text-fg-muted">{x.label}</p>
          </div>
        ))}
      </div>
    </section>
  );
}

function Count({ value }: { value: number }) {
  const el = useRef<HTMLSpanElement>(null);
  useLayoutEffect(() => (el.current ? countUp(el.current, value, (n) => String(Math.round(n))) : undefined), [value]);
  return <span ref={el}>{value}</span>;
}

/** Pinned while scrolling: three promises appear one after another (no invented numbers). */
function Statements() {
  const lines = [t("Mọi hành động có tác động đều chờ người duyệt."), t("Mọi bước đều được lưu để xem và chạy lại."), t("Dữ liệu của bạn ở lại máy chủ của bạn.")];
  return (
    <section className="relative" data-pin>
      <div className="pin-stage relative h-screen overflow-hidden px-4">
        <div className="orb orb-a left-1/2 top-1/2 h-80 w-[40rem] -translate-x-1/2 -translate-y-1/2 opacity-30" />
        {lines.map((l) => (
          <p key={l} className="pin-line gradient-text absolute inset-x-4 top-1/2 mx-auto max-w-4xl -translate-y-1/2 text-center text-4xl font-medium leading-tight tracking-tight sm:text-6xl" data-pin-line>{l}</p>
        ))}
      </div>
    </section>
  );
}

function Features() {
  const items = [
    { icon: <Bot size={20} />, title: t("Chuyên gia tự chọn"), text: t("Trợ lý tự nạp đúng nhóm công cụ theo câu hỏi: đọc file, tạo báo cáo, biểu đồ, xử lý ảnh, tra tri thức.") },
    { icon: <Library size={20} />, title: t("Tri thức trích nguồn"), text: t("Tìm theo nghĩa và đồ thị quan hệ trên tài liệu nội bộ; câu trả lời có chip nguồn.") },
    { icon: <ShieldCheck size={20} />, title: t("Duyệt trước khi làm"), text: t("Thẻ duyệt ngay trong Chat: duyệt, từ chối hoặc sửa tham số.") },
    { icon: <KeyRound size={20} />, title: t("Key và gói của bạn"), text: t("OpenAI, Anthropic, DeepSeek, Gemini… hoặc gói GitHub Copilot của chính bạn.") },
    { icon: <Workflow size={20} />, title: t("Admin Dashboard cho người dựng agent"), text: t("Agent, công cụ, playground, trace từng bước, chi phí, bộ eval, môi trường dev/prod.") },
    { icon: <Plug size={20} />, title: t("Dùng từ app bạn quen"), text: t("Claude Code, Codex, Antigravity gọi công cụ và tri thức của workspace qua MCP, có duyệt và nhật ký.") },
  ];
  return (
    <section id="features" className="mx-auto max-w-6xl scroll-mt-24 px-4 py-24">
      <Head tag={t("Tính năng")} title={t("Một nền tảng, từ câu hỏi tới hành động")} />
      <div className="grid gap-4 sm:grid-cols-2 lg:grid-cols-3" data-stagger>
        {items.map((x) => (
          <div key={x.title} className="lcard lcard-glow flex flex-col p-7">
            <div className="flex items-center gap-3"><span className="grid size-10 place-items-center rounded-lg bg-primary/15 text-primary">{x.icon}</span><h3 className="text-lg font-medium">{x.title}</h3></div>
            <p className="mt-4 text-sm leading-relaxed text-fg-muted">{x.text}</p>
          </div>
        ))}
      </div>
    </section>
  );
}

function Steps() {
  const steps = [
    { n: "01", title: t("Tạo tài khoản"), text: t("Đăng ký bằng email; bạn có ngay một workspace riêng.") },
    { n: "02", title: t("Hỏi và đính kèm"), text: t("Gõ câu hỏi, thả file vào; chọn model nếu muốn.") },
    { n: "03", title: t("Duyệt và theo dõi"), text: t("Duyệt các hành động quan trọng, xem lại từng bước khi cần.") },
  ];
  return (
    <section className="mx-auto max-w-6xl px-4 py-24">
      <Head tag={t("Cách bắt đầu")} title={t("Ba bước là dùng được")} />
      <div className="relative">
        <div className="absolute left-0 right-0 top-[1.1rem] hidden h-px bg-line md:block"><div className="h-full bg-gradient-to-r from-violet-500 to-fuchsia-400" data-line /></div>
        <div className="grid gap-8 md:grid-cols-3" data-stagger>
          {steps.map((s) => (
            <div key={s.n} className="relative">
              <span className="relative grid size-9 place-items-center rounded-lg bg-gradient-to-b from-violet-400 to-violet-700 font-mono text-xs text-white shadow-[0_0_20px_rgb(139_92_246/.6)]">{s.n}</span>
              <h3 className="mt-5 text-lg font-medium">{s.title}</h3>
              <p className="mt-2 text-sm text-fg-muted">{s.text}</p>
            </div>
          ))}
        </div>
      </div>
    </section>
  );
}

function Mcp() {
  return (
    <section id="mcp" className="mx-auto max-w-6xl scroll-mt-24 px-4 py-16">
      <div className="lcard grid items-center gap-10 overflow-hidden p-7 sm:p-12 lg:grid-cols-2" data-rise>
        <div>
          <span className="tag"><Plug size={12} /> MCP</span>
          <h2 className="mt-5 text-3xl font-medium tracking-tight sm:text-4xl" data-words aria-label={t("Dùng từ Claude Code, Codex, Antigravity")}><Words text={t("Dùng từ Claude Code, Codex, Antigravity")} /></h2>
          <p className="mt-4 text-fg-muted">{t("Đã quen app của hãng? Giữ nguyên. App đó chạy model bằng gói của bạn, còn Copilot cung cấp công cụ và tri thức của workspace — vẫn qua quy tắc, vẫn ghi lại từng lời gọi.")}</p>
          <a href="/guide" className="mt-6 inline-flex items-center gap-1 text-sm text-violet-300 hover:underline">{t("Cách kết nối")} <ArrowRight size={14} /></a>
        </div>
        <pre className="overflow-x-auto rounded-xl border border-line bg-bg/80 p-5 font-mono text-xs leading-relaxed text-fg-muted">
          <span className="text-fg-subtle"><Terminal size={12} className="mr-1 inline" />claude code</span>{"\n"}
          <span className="text-emerald-400">$</span> claude mcp add --transport http copilot \{"\n"}
          {"    "}https://api.&lt;domain&gt;/mcp \{"\n"}
          {"    "}--header "Authorization: Bearer cpk_…"{"\n\n"}
          <span className="text-fg-subtle">{t("# key tạo trong Chat → Key của tôi")}</span>
        </pre>
      </div>
    </section>
  );
}

function GuideTeaser() {
  return (
    <section className="mx-auto max-w-6xl px-4 py-8">
      <a href="/guide" className="lcard lcard-glow group flex flex-col gap-4 p-7 sm:flex-row sm:items-center" data-rise>
        <span className="grid size-12 place-items-center rounded-xl bg-primary/15 text-primary"><BookOpen size={22} /></span>
        <div className="flex-1">
          <h3 className="text-lg font-medium">{t("Hướng dẫn dùng Chat")}</h3>
          <p className="mt-1 text-sm text-fg-muted">{t("Bắt đầu, đính kèm file, đọc thẻ duyệt, dùng key riêng, kết nối Claude Code — đọc trong 5 phút.")}</p>
        </div>
        <span className="inline-flex items-center gap-1 text-sm text-violet-300 group-hover:underline">{t("Đọc hướng dẫn")} <ArrowRight size={14} /></span>
      </a>
    </section>
  );
}

function Faq() {
  const qa = [
    { q: t("Dữ liệu của tôi nằm ở đâu?"), a: t("Trên máy chủ Copilot của tổ chức bạn. Nội dung chỉ đi tới model bạn chọn để trả lời.") },
    { q: t("Có cần API key không?"), a: t("Không bắt buộc: hệ thống có model mặc định. Bạn có thể thêm key riêng hoặc nối gói GitHub Copilot.") },
    { q: t("Trợ lý có tự ý làm gì không?"), a: t("Không. Công cụ có tác động luôn qua quy tắc của workspace và chờ người duyệt.") },
    { q: t("Dùng được trên điện thoại?"), a: t("Có, giao diện Chat co giãn tới màn hình nhỏ; hỗ trợ tiếng Việt và tiếng Anh.") },
  ];
  return (
    <section className="mx-auto max-w-3xl px-4 py-24">
      <Head tag={t("Hỏi đáp")} title={t("Câu hỏi thường gặp")} />
      <div className="space-y-3" data-stagger>
        {qa.map((x) => (
          <details key={x.q} className="lcard group p-5">
            <summary className="flex cursor-pointer list-none items-center justify-between gap-3 font-medium">{x.q}<ChevronDown size={18} className="shrink-0 text-fg-subtle transition-transform group-open:rotate-180" /></summary>
            <p className="mt-3 text-sm text-fg-muted">{x.a}</p>
          </details>
        ))}
      </div>
    </section>
  );
}

function FinalCta() {
  return (
    <section className="relative overflow-hidden">
      <div className="dots pointer-events-none absolute inset-0 rotate-180" />
      <div className="orb orb-a bottom-[-12rem] left-1/2 h-96 w-[48rem] -translate-x-1/2 opacity-60" />
      <div className="relative mx-auto max-w-3xl px-4 py-32 text-center">
        <h2 className="text-4xl font-medium tracking-tight sm:text-6xl" data-words aria-label={t("Sẵn sàng thử?")}><Words text={t("Sẵn sàng thử?")} /></h2>
        <p className="mt-4 text-fg-muted" data-rise>{t("Đăng nhập bằng tài khoản của tổ chức, hoặc tạo tài khoản mới nếu máy chủ mở đăng ký.")}</p>
        <div className="mt-9 flex flex-wrap justify-center gap-3" data-rise>
          <a href="/chat/" className="pill pill-primary">{t("Mở Chat")} <ArrowRight size={16} /></a>
          <a href="/chat/?signup=1" className="pill pill-ghost">{t("Tạo tài khoản")}</a>
        </div>
      </div>
    </section>
  );
}
