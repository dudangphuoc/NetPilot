import { ArrowRight, BookOpen, Bot, Check, FileText, GitBranch, KeyRound, Library, Plug, ShieldCheck, Sparkles, Terminal, Workflow } from "lucide-react";
import { t } from "@copilot/ui";
import { Footer, Nav } from "./Chrome";
import { Status } from "./Status";

const works = ["Ollama", "DeepSeek", "OpenAI", "Anthropic", "Gemini", "OpenRouter", "GitHub Copilot", "Claude Code", "Codex", "Antigravity", "PostgreSQL", "pgvector"];

/** Product page at "/": what Copilot is, a tiny live status, the Chat guide and the way in (sign in / sign up). */
export function Landing() {
  return (
    <div className="min-h-full bg-bg text-fg">
      <Nav />
      <Hero />
      <WorksWith />
      <Values />
      <Features />
      <section id="status" className="mx-auto max-w-6xl scroll-mt-20 px-4 py-16">
        <SectionHead eyebrow={t("Đang chạy")} title={t("Nhìn vào hệ thống ngay lúc này")} text={t("Một lát cắt nhỏ của DevTools: số liệu tổng hợp 24 giờ qua, cập nhật mỗi phút. Không có tên, không có nội dung hội thoại.")} />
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

function Hero() {
  return (
    <section className="relative overflow-hidden">
      <div className="glow pointer-events-none absolute inset-0" />
      <div className="grid-lines pointer-events-none absolute inset-0" />
      <div className="relative mx-auto grid max-w-6xl items-center gap-12 px-4 pb-16 pt-16 lg:grid-cols-[1.05fr_1fr] lg:pt-24">
        <div>
          <span className="inline-flex items-center gap-2 rounded-full border border-line bg-surface/60 px-3 py-1 text-xs text-fg-muted">
            <Sparkles size={14} className="text-primary" /> {t("Nền tảng agent AI tự host")}
          </span>
          <h1 className="mt-5 text-4xl font-bold leading-tight tracking-tight sm:text-5xl lg:text-6xl">
            <span className="gradient-text">{t("Trợ lý AI cho đội của bạn")}</span>
            <br />
            {t("có quy tắc, có dấu vết.")}
          </h1>
          <p className="mt-5 max-w-xl text-lg text-fg-muted">
            {t("Chat với tài liệu nội bộ, để trợ lý dùng công cụ thay bạn — mọi hành động quan trọng đều chờ người duyệt, mọi bước đều xem lại được. Chạy trên hạ tầng của bạn, với model bạn chọn.")}
          </p>
          <div className="mt-8 flex flex-wrap gap-3">
            <a href="/chat/" className="btn-primary inline-flex items-center gap-2 px-5 py-2.5">{t("Bắt đầu chat")} <ArrowRight size={16} /></a>
            <a href="/chat/?signup=1" className="btn-ghost inline-flex items-center gap-2 border border-line px-5 py-2.5">{t("Tạo tài khoản")}</a>
          </div>
          <ul className="mt-6 flex flex-wrap gap-x-5 gap-y-2 text-sm text-fg-muted">
            {[t("Dữ liệu ở lại máy chủ của bạn"), t("Dùng key hoặc gói của riêng bạn"), t("Tiếng Việt & English")].map((x) => (
              <li key={x} className="flex items-center gap-1.5"><Check size={14} className="text-success" />{x}</li>
            ))}
          </ul>
        </div>
        <ChatPreview />
      </div>
    </section>
  );
}

/** A drawn (not screenshot) Chat window: question, tool call, cited answer and an approval card. */
function ChatPreview() {
  return (
    <div className="relative">
      <div className="absolute -inset-4 rounded-3xl bg-primary/20 blur-3xl" />
      <div className="relative overflow-hidden rounded-2xl border border-line bg-surface shadow-2xl">
        <div className="flex items-center gap-2 border-b border-line px-4 py-3">
          <span className="size-3 rounded-full bg-danger/70" /><span className="size-3 rounded-full bg-warning/70" /><span className="size-3 rounded-full bg-success/70" />
          <span className="ml-3 text-xs text-fg-subtle">copilot · chat</span>
        </div>
        <div className="space-y-4 p-5 text-sm">
          <div className="ml-auto w-fit max-w-[85%] rounded-2xl bg-primary px-4 py-2 text-primary-fg">{t("Công tác Nhật 5 ngày được phụ cấp bao nhiêu? Ai duyệt?")}</div>
          <div className="flex items-center gap-2 text-xs text-fg-muted"><Library size={14} /> {t("Đã dùng")} <code className="rounded bg-surface-2 px-1.5 py-0.5">knowledge_search</code> · 0,6 s</div>
          <div className="max-w-[90%] space-y-2 rounded-2xl bg-surface-2 px-4 py-3">
            <p>{t("300 USD (60 USD/ngày × 5 ngày), khách sạn tính riêng; chuyến đi cần Giám đốc duyệt.")}</p>
            <span className="inline-flex items-center gap-1 rounded-full border border-line px-2 py-0.5 text-xs text-fg-muted"><FileText size={12} /> [1] {t("Quy chế công tác phí")}</span>
          </div>
          <div className="rounded-xl border border-warning/40 bg-warning/10 p-3">
            <div className="flex items-center gap-2 text-xs font-medium text-warning"><ShieldCheck size={14} /> {t("Cần bạn duyệt")}</div>
            <div className="mt-1 font-mono text-xs text-fg-muted">ticket_close · id="T-12"</div>
            <div className="mt-2 flex gap-2 text-xs">
              <span className="rounded-md border border-line px-2 py-1">{t("Từ chối")}</span>
              <span className="rounded-md bg-primary px-2 py-1 text-primary-fg">{t("Phê duyệt")}</span>
            </div>
          </div>
        </div>
      </div>
    </div>
  );
}

function WorksWith() {
  return (
    <section className="border-y border-line/60 bg-surface/40 py-6">
      <p className="mb-4 text-center text-xs uppercase tracking-widest text-fg-subtle">{t("Chạy với model và công cụ bạn đang dùng")}</p>
      <div className="marquee overflow-hidden">
        <div className="flex w-max gap-3">
          {[...works, ...works].map((w, i) => (
            <span key={i} className="whitespace-nowrap rounded-full border border-line bg-bg px-4 py-1.5 text-sm text-fg-muted">{w}</span>
          ))}
        </div>
      </div>
    </section>
  );
}

function SectionHead({ eyebrow, title, text }: { eyebrow: string; title: string; text?: string }) {
  return (
    <div className="mx-auto mb-10 max-w-2xl text-center">
      <p className="text-sm font-medium text-primary">{eyebrow}</p>
      <h2 className="mt-2 text-3xl font-bold tracking-tight sm:text-4xl">{title}</h2>
      {text && <p className="mt-3 text-fg-muted">{text}</p>}
    </div>
  );
}

function Values() {
  const items = [
    { icon: <KeyRound size={20} />, title: t("Dữ liệu ở lại với bạn"), text: t("Hội thoại, file và kho tri thức nằm trong cơ sở dữ liệu của tổ chức. Model chạy nội bộ hoặc qua key bạn chọn.") },
    { icon: <ShieldCheck size={20} />, title: t("Mọi hành động có quy tắc"), text: t("Công cụ có tác động phải được người duyệt; quy tắc theo workspace, có công tắc dừng khẩn cấp và nhật ký kiểm toán.") },
    { icon: <GitBranch size={20} />, title: t("Thấy được từng bước"), text: t("Mỗi lượt chạy lưu đủ: model, công cụ, tham số, kết quả, thời gian và chi phí — xem lại, chạy lại, chấm điểm.") },
  ];
  return (
    <section className="mx-auto max-w-6xl px-4 py-20">
      <SectionHead eyebrow={t("Vì sao Copilot")} title={t("AI hữu ích mà không mất kiểm soát")} />
      <div className="grid gap-4 md:grid-cols-3">
        {items.map((x) => (
          <div key={x.title} className="rounded-2xl border border-line bg-surface p-6">
            <div className="grid size-10 place-items-center rounded-xl bg-primary/15 text-primary">{x.icon}</div>
            <h3 className="mt-4 font-semibold">{x.title}</h3>
            <p className="mt-2 text-sm text-fg-muted">{x.text}</p>
          </div>
        ))}
      </div>
    </section>
  );
}

function Features() {
  const items = [
    { icon: <Bot size={20} />, title: t("Chuyên gia tự chọn"), text: t("Trợ lý tự nạp đúng nhóm công cụ theo câu hỏi: đọc file, tạo báo cáo, biểu đồ, xử lý ảnh, tra tri thức."), wide: true },
    { icon: <Library size={20} />, title: t("Tri thức trích nguồn"), text: t("Tìm theo nghĩa và đồ thị quan hệ trên tài liệu nội bộ; câu trả lời có chip nguồn.") },
    { icon: <ShieldCheck size={20} />, title: t("Duyệt trước khi làm"), text: t("Thẻ duyệt ngay trong Chat: duyệt, từ chối hoặc sửa tham số.") },
    { icon: <KeyRound size={20} />, title: t("Key và gói của bạn"), text: t("OpenAI, Anthropic, DeepSeek, Gemini… hoặc gói GitHub Copilot của chính bạn.") },
    { icon: <Workflow size={20} />, title: t("DevTools cho người dựng agent"), text: t("Agent, công cụ, playground, trace từng bước, chi phí, bộ eval, môi trường dev/prod."), wide: true },
  ];
  return (
    <section id="features" className="mx-auto max-w-6xl scroll-mt-20 px-4 py-16">
      <SectionHead eyebrow={t("Tính năng")} title={t("Một nền tảng, từ câu hỏi tới hành động")} />
      <div className="grid gap-4 md:grid-cols-3">
        {items.map((x) => (
          <div key={x.title} className={`rounded-2xl border border-line bg-gradient-to-b from-surface to-bg p-6 ${x.wide ? "md:col-span-2" : ""}`}>
            <div className="flex items-center gap-3"><span className="text-primary">{x.icon}</span><h3 className="font-semibold">{x.title}</h3></div>
            <p className="mt-3 text-sm text-fg-muted">{x.text}</p>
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
    <section className="mx-auto max-w-6xl px-4 py-16">
      <SectionHead eyebrow={t("Cách bắt đầu")} title={t("Ba bước là dùng được")} />
      <div className="grid gap-4 md:grid-cols-3">
        {steps.map((s) => (
          <div key={s.n} className="rounded-2xl border border-line bg-surface p-6">
            <div className="font-mono text-sm text-primary">{s.n}</div>
            <h3 className="mt-2 font-semibold">{s.title}</h3>
            <p className="mt-2 text-sm text-fg-muted">{s.text}</p>
          </div>
        ))}
      </div>
    </section>
  );
}

function Mcp() {
  return (
    <section id="mcp" className="mx-auto max-w-6xl scroll-mt-20 px-4 py-16">
      <div className="grid items-center gap-8 rounded-3xl border border-line bg-surface p-6 sm:p-10 lg:grid-cols-2">
        <div>
          <span className="inline-flex items-center gap-2 text-sm font-medium text-primary"><Plug size={16} /> MCP</span>
          <h2 className="mt-2 text-3xl font-bold tracking-tight">{t("Dùng từ Claude Code, Codex, Antigravity")}</h2>
          <p className="mt-3 text-fg-muted">{t("Đã quen app của hãng? Giữ nguyên. App đó chạy model bằng gói của bạn, còn Copilot cung cấp công cụ và tri thức của workspace — vẫn qua quy tắc, vẫn ghi lại từng lời gọi.")}</p>
          <a href="/guide" className="mt-5 inline-flex items-center gap-1 text-sm text-primary hover:underline">{t("Cách kết nối")} <ArrowRight size={14} /></a>
        </div>
        <pre className="overflow-x-auto rounded-xl border border-line bg-bg p-4 font-mono text-xs leading-relaxed text-fg-muted">
          <span className="text-fg-subtle"><Terminal size={12} className="mr-1 inline" />claude code</span>{"\n"}
          <span className="text-success">$</span> claude mcp add --transport http copilot \{"\n"}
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
      <a href="/guide" className="group flex flex-col gap-4 rounded-2xl border border-line bg-gradient-to-r from-primary/10 to-transparent p-6 sm:flex-row sm:items-center">
        <span className="grid size-12 place-items-center rounded-xl bg-primary/15 text-primary"><BookOpen size={22} /></span>
        <div className="flex-1">
          <h3 className="font-semibold">{t("Hướng dẫn dùng Chat")}</h3>
          <p className="mt-1 text-sm text-fg-muted">{t("Bắt đầu, đính kèm file, đọc thẻ duyệt, dùng key riêng, kết nối Claude Code — đọc trong 5 phút.")}</p>
        </div>
        <span className="inline-flex items-center gap-1 text-sm text-primary group-hover:underline">{t("Đọc hướng dẫn")} <ArrowRight size={14} /></span>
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
    <section className="mx-auto max-w-3xl px-4 py-16">
      <SectionHead eyebrow={t("Hỏi đáp")} title={t("Câu hỏi thường gặp")} />
      <div className="space-y-3">
        {qa.map((x) => (
          <details key={x.q} className="group rounded-xl border border-line bg-surface p-4">
            <summary className="cursor-pointer list-none font-medium marker:hidden">{x.q}</summary>
            <p className="mt-2 text-sm text-fg-muted">{x.a}</p>
          </details>
        ))}
      </div>
    </section>
  );
}

function FinalCta() {
  return (
    <section className="relative overflow-hidden">
      <div className="glow pointer-events-none absolute inset-0 rotate-180" />
      <div className="relative mx-auto max-w-3xl px-4 py-24 text-center">
        <h2 className="text-3xl font-bold tracking-tight sm:text-4xl">{t("Sẵn sàng thử?")}</h2>
        <p className="mt-3 text-fg-muted">{t("Đăng nhập bằng tài khoản của tổ chức, hoặc tạo tài khoản mới nếu máy chủ mở đăng ký.")}</p>
        <div className="mt-8 flex flex-wrap justify-center gap-3">
          <a href="/chat/" className="btn-primary inline-flex items-center gap-2 px-5 py-2.5">{t("Mở Chat")} <ArrowRight size={16} /></a>
          <a href="/chat/?signup=1" className="btn-ghost inline-flex items-center gap-2 border border-line px-5 py-2.5">{t("Tạo tài khoản")}</a>
        </div>
      </div>
    </section>
  );
}
