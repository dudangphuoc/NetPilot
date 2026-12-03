import { useLayoutEffect, useRef, type ReactNode } from "react";
import { ArrowRight, BarChart3, BookOpen, Bot, ChevronDown, FileText, GitBranch, GitMerge, History, KeyRound, Library, ListChecks, MessageSquare, Plug, ShieldCheck, Terminal, Workflow } from "lucide-react";
import { DotField, t } from "@copilot/ui";
import { Footer, Nav } from "./Chrome";
import { Maker } from "./Maker";
import { McpFlow } from "./McpFlow";
import { Demo } from "./Demo";
import { animate, countUp } from "./motion";
import { Status } from "./Status";
import { StepCards } from "./Steps";
import { Words } from "./Words";

const works = ["Ollama", "DeepSeek", "OpenAI", "Anthropic", "Gemini", "OpenRouter", "GitHub Copilot", "Claude Code", "Codex", "Antigravity", "PostgreSQL", "pgvector"];

export function Landing() {
  const root = useRef<HTMLDivElement>(null);
  useLayoutEffect(() => (root.current ? animate(root.current) : undefined), []);
  return (
    <div ref={root} className="landing isolate min-h-full overflow-x-clip">
      <DotField fixed ripple className="-z-10 [mask-image:linear-gradient(to_bottom,black,rgb(0_0_0/.55))]" />
      <Nav />
      <Hero />
      <div className="section-veil relative">
      <WorksWith />
      <Values />
      <Numbers />
      <Features />
      <TaskHub />
      <section id="status" className="site scroll-mt-24 py-24">
        <Head eyebrow={t("Trực tiếp")} title={t("Hệ thống, ngay lúc này.")} text={t("Đo trực tiếp từ máy chủ này mỗi phút. Không có tên người dùng, không có nội dung hội thoại.")} />
        <Status />
      </section>
      <Steps />
      <Mcp />
      <GuideTeaser />
      <Maker />
      <Faq />
      </div>
      <FinalCta />
      <Footer />
    </div>
  );
}

function Head({ eyebrow, title, text, center }: { eyebrow: string; title: string; text?: string; center?: boolean }) {
  return (
    <div className={center ? "mx-auto mb-12 max-w-2xl text-center" : "mb-12 max-w-2xl"}>
      <div className="eyebrow" data-rise>{eyebrow}</div>
      <h2 className="heading mt-4 text-balance" data-words aria-label={title}><Words text={title} /></h2>
      {text && <p className="mt-4 text-fg-muted" data-rise>{text}</p>}
    </div>
  );
}

function Hero() {
  return (
    <section className="relative pt-32 md:pt-40">
      <div aria-hidden className="pointer-events-none absolute inset-x-0 top-0 h-[36rem] bg-[radial-gradient(48rem_22rem_at_50%_0%,color-mix(in_oklab,var(--t-primary)_16%,transparent),transparent_70%)]" />
      <div className="site relative flex flex-col items-center text-center">
        <a href="#demo" data-intro-fade className="mb-7 inline-flex max-w-full items-center gap-2 rounded-full border border-line bg-bg/60 py-1 pl-1 pr-3 text-[13px] text-fg-muted transition-colors hover:border-fg-subtle hover:text-fg">
          <span className="shrink-0 whitespace-nowrap rounded-full bg-primary/15 px-2 py-0.5 text-[11px] font-medium text-accent">{t("Tự host")}</span>
          <span className="truncate">{t("Model của bạn, quy tắc của bạn, máy chủ của bạn")}</span>
          <ArrowRight size={13} className="shrink-0" />
        </a>
        <h1 className="display max-w-5xl text-balance" data-intro aria-label={t("Không chỉ trả lời — kết nối tài liệu và công cụ cho mọi AI của đội bạn.")}>
          {headline(t("Không chỉ trả lời — kết nối tài liệu và công cụ cho mọi AI của đội bạn.")).map((part, i) => (
            <span key={i} className={i ? "block text-fg-muted" : "block"}><Words text={part} /></span>
          ))}
        </h1>
        <p className="lede mt-6 max-w-[46rem] text-balance text-fg-muted" data-intro-fade>
          {t("Làm việc cùng đội bạn ngay trong Chat hoặc từ Claude Code, Codex, Antigravity qua MCP — tự host trên máy chủ của bạn, dùng model bạn chọn, kiểm soát và ghi lại mọi bước.")}
        </p>
        <div className="mt-9 flex flex-wrap justify-center gap-3" data-intro-fade>
          <a href="/chat/" className="btn-l btn-solid">{t("Mở Chat")} <ArrowRight size={16} /></a>
          <a href="/chat/?signup=1" className="btn-l btn-line">{t("Tạo tài khoản")}</a>
        </div>
        <p className="mt-6 flex flex-col items-center gap-1 text-[13px] text-fg-subtle sm:flex-row sm:flex-wrap sm:justify-center sm:gap-x-3" data-intro-fade>
          {[t("Dữ liệu ở lại máy chủ của bạn"), t("Dùng key hoặc gói của riêng bạn"), t("Tiếng Việt & English")].map((x, i) => (
            <span key={x} className="flex items-center gap-3">{i > 0 && <span aria-hidden className="hidden size-1 rounded-full bg-line sm:block" />}{x}</span>
          ))}
        </p>
      </div>
      <div id="demo" className="site relative mt-14 scroll-mt-24 md:mt-20" data-intro-fade><Demo /></div>
    </section>
  );
}

function headline(text: string): string[] {
  const m = /^(.+?(?:\.|—))\s+(.+)$/.exec(text);
  return m ? [m[1], m[2]] : [text];
}

function WorksWith() {
  return (
    <section className="py-16">
      <p className="site mb-6 text-center text-sm font-medium text-fg-muted" data-rise>{t("Chạy với model và công cụ bạn đang dùng")}</p>
      <div className="site marquee overflow-hidden">
        <div className="flex w-max gap-10 pr-10" data-marquee>
          {[...works, ...works, ...works, ...works].map((w, i) => <span key={i} className="whitespace-nowrap text-[15px] font-medium tracking-tight text-fg-muted">{w}</span>)}
        </div>
      </div>
    </section>
  );
}

function Card({ icon, title, children }: { icon: ReactNode; title: string; children: ReactNode }) {
  return (
    <div className="lcard p-6">
      <span className="text-accent">{icon}</span>
      <h3 className="mt-4 text-[15px] font-medium">{title}</h3>
      <p className="mt-2 text-sm leading-relaxed text-fg-muted">{children}</p>
    </div>
  );
}

function Values() {
  return (
    <section className="site py-24">
      <Head eyebrow={t("Vì sao Copilot")} title={t("Hữu ích, mà vẫn trong tầm kiểm soát.")} />
      <div className="grid gap-3 md:grid-cols-3" data-stagger>
        <Card icon={<KeyRound size={18} />} title={t("Dữ liệu ở lại với bạn")}>{t("Hội thoại, file và kho tri thức nằm trong cơ sở dữ liệu của tổ chức bạn. Nội dung chỉ đi tới model bạn chọn, và chỉ để trả lời.")}</Card>
        <Card icon={<ShieldCheck size={18} />} title={t("Quy tắc đi trước hành động")}>{t("Công cụ có tác động phải qua quy tắc của workspace và chờ người duyệt. Có công tắc dừng khẩn cấp và nhật ký kiểm toán.")}</Card>
        <Card icon={<GitBranch size={18} />} title={t("Bước nào cũng có dấu vết")}>{t("Mỗi lượt chạy lưu model, công cụ, tham số, kết quả, thời gian và chi phí — để xem lại, chạy lại và chấm điểm.")}</Card>
      </div>
    </section>
  );
}

function Numbers() {
  const items = [
    { n: 13, suffix: "", label: t("công cụ có sẵn cho trợ lý") },
    { n: 7, suffix: "+", label: t("nhà cung cấp model, và mọi API tương thích OpenAI") },
    { n: 4, suffix: "", label: t("app dùng Copilot qua MCP") },
    { n: 130, suffix: "+", label: t("kịch bản kiểm thử tự động chạy mỗi bản phát hành") },
  ];
  return (
    <section className="site py-12">
      <div className="grid grid-cols-2 border-y border-line lg:grid-cols-4" data-stagger>
        {items.map((x, i) => (
          <div key={x.label} className={`px-4 py-10 text-center ${i % 2 ? "border-l border-line" : ""} ${i === 2 ? "lg:border-l" : ""} ${i >= 2 ? "border-t border-line lg:border-t-0" : ""}`}>
            <div className="text-5xl font-medium tabular-nums tracking-[-0.04em] sm:text-6xl"><Count value={x.n} />{x.suffix}</div>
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

function Features() {
  return (
    <section id="features" className="site scroll-mt-24 py-24">
      <Head eyebrow={t("Tính năng")} title={t("Từ câu hỏi tới việc đã xong.")} />
      <div className="grid gap-3 sm:grid-cols-2 lg:grid-cols-3" data-stagger>
        <Card icon={<Bot size={18} />} title={t("Tự chọn đúng chuyên gia")}>{t("Trợ lý nạp đúng nhóm công cụ cho từng câu hỏi: đọc file, viết báo cáo, vẽ biểu đồ, xử lý ảnh, tra tri thức.")}</Card>
        <Card icon={<Library size={18} />} title={t("Câu trả lời có nguồn")}>{t("Tìm theo nghĩa và theo quan hệ trong tài liệu nội bộ; câu trả lời dẫn về đúng đoạn đã dùng.")}</Card>
        <Card icon={<ShieldCheck size={18} />} title={t("Duyệt ngay trong Chat")}>{t("Thẻ duyệt hiện ngay trong hội thoại: duyệt, từ chối, hoặc sửa tham số trước khi chạy.")}</Card>
        <Card icon={<KeyRound size={18} />} title={t("Key và gói của bạn")}>{t("OpenAI, Anthropic, DeepSeek, Gemini, Ollama chạy nội bộ — hoặc gói GitHub Copilot bạn đang trả.")}</Card>
        <Card icon={<Workflow size={18} />} title={t("Admin Dashboard cho người dựng agent")}>{t("Agent, công cụ, playground, trace từng bước, chi phí, bộ eval và môi trường dev/prod ở một chỗ.")}</Card>
        <Card icon={<Plug size={18} />} title={t("Dùng từ app bạn quen")}>{t("Claude Code, Codex, Antigravity gọi công cụ và tri thức của workspace qua MCP, có duyệt và nhật ký.")}</Card>
      </div>
    </section>
  );
}

function TaskHub() {
  return (
    <section id="tasks" className="site scroll-mt-24 py-24">
      <Head eyebrow={t("Quản lý task")} title={t("Từ kế hoạch tới release, có trí nhớ.")} text={t("Task, PR, review, release và quyết định nằm chung một chỗ, ghi lại để tra cứu về sau. Mỗi phần bật tắt theo workspace.")} />
      <div className="grid gap-3 sm:grid-cols-2 lg:grid-cols-3" data-stagger>
        <Card icon={<ListChecks size={18} />} title={t("Đồng bộ hai chiều với Jira")}>{t("Nhập issue, đồng bộ trạng thái, bình luận và worklog theo webhook và lịch; xung đột hiện ngay trong task để chọn bên giữ.")}</Card>
        <Card icon={<GitMerge size={18} />} title={t("PR, review và merge")}>{t("Gắn nhiều PR từ nhiều repo GitHub vào một task. Review bằng Claude Code, Codex, Antigravity qua MCP, rồi bấm merge, squash hoặc rebase.")}</Card>
        <Card icon={<History size={18} />} title={t("Bảng ghi nhớ của dự án")}>{t("Dòng thời gian từ kế hoạch, task, PR tới release, kèm quyết định và ghi chú. Copilot soạn ghi chú release, bạn duyệt rồi publish.")}</Card>
        <Card icon={<FileText size={18} />} title={t("Báo cáo theo template của bạn")}>{t("Tải template DOCX lên, chỉnh từng section, xuất PDF cho các task đã chọn.")}</Card>
        <Card icon={<BarChart3 size={18} />} title={t("Chỉ số chất lượng theo người")}>{t("Đúng hạn, mở lại, thời gian làm theo từng tháng, có cỡ mẫu và không có điểm tổng; xuất được PDF.")}</Card>
        <Card icon={<MessageSquare size={18} />} title={t("Hỏi Copilot ngay trong task")}>{t("Khung chat bên cạnh task đã có sẵn ngữ cảnh: tóm tắt, soạn mô tả, gợi ý bước tiếp theo.")}</Card>
      </div>
      <a href="/tasks/" className="mt-8 inline-flex items-center gap-1 text-sm text-fg underline decoration-line underline-offset-4 transition-colors hover:decoration-fg">{t("Mở trang Task")} <ArrowRight size={14} /></a>
    </section>
  );
}

function Steps() {
  return (
    <section className="site py-24">
      <Head eyebrow={t("Cách bắt đầu")} title={t("Ba bước là dùng được")} />
      <StepCards />
    </section>
  );
}

function Mcp() {
  return (
    <section id="mcp" className="site scroll-mt-24 py-16">
      <div className="lcard grid items-center gap-10 overflow-hidden p-7 sm:p-12 lg:grid-cols-2" data-rise>
        <div>
          <div className="eyebrow">MCP</div>
          <h2 className="mt-4 text-3xl font-medium tracking-[-0.03em] sm:text-4xl" data-words aria-label={t("Dùng từ Claude Code, Codex, Antigravity")}><Words text={t("Dùng từ Claude Code, Codex, Antigravity")} /></h2>
          <p className="mt-4 text-fg-muted">{t("Đã quen app của hãng? Giữ nguyên. App đó chạy model bằng gói của bạn, còn Copilot cung cấp công cụ và tri thức của workspace — vẫn qua quy tắc, vẫn ghi lại từng lời gọi.")}</p>
          <a href="/guide" className="mt-6 inline-flex items-center gap-1 text-sm text-fg underline decoration-line underline-offset-4 transition-colors hover:decoration-fg">{t("Cách kết nối")} <ArrowRight size={14} /></a>
          <pre className="mt-8 overflow-x-auto rounded-md border border-line bg-bg p-4 font-mono text-[11px] leading-relaxed text-fg-muted">
            <span className="text-fg-subtle"><Terminal size={12} className="mr-1 inline" />claude code</span>{"\n"}
            <span className="text-success">$</span> claude mcp add --transport http copilot \{"\n"}
            {"    "}https://api.&lt;domain&gt;/mcp \{"\n"}
            {"    "}--header "Authorization: Bearer cpk_…"{"\n\n"}
            <span className="text-fg-subtle">{t("# key tạo trong Chat → Key của tôi")}</span>
          </pre>
        </div>
        <McpFlow />
      </div>
    </section>
  );
}

function GuideTeaser() {
  return (
    <section className="site py-8">
      <a href="/guide" className="lcard group flex flex-col gap-4 p-6 transition-colors hover:border-fg-subtle sm:flex-row sm:items-center" data-rise>
        <BookOpen size={20} className="shrink-0 text-accent" />
        <div className="flex-1">
          <h3 className="font-medium">{t("Hướng dẫn dùng Chat")}</h3>
          <p className="mt-1 text-sm text-fg-muted">{t("Bắt đầu, đính kèm file, đọc thẻ duyệt, dùng key riêng, kết nối Claude Code — đọc trong 5 phút.")}</p>
        </div>
        <span className="inline-flex items-center gap-1 text-sm text-fg-muted transition-colors group-hover:text-fg">{t("Đọc hướng dẫn")} <ArrowRight size={14} /></span>
      </a>
    </section>
  );
}

function Faq() {
  const qa = [
    { q: t("Copilot khác ChatGPT hay Claude ở điểm nào?"), a: t("Những app đó chạy trên hạ tầng của hãng. Copilot chạy trên máy chủ của bạn, làm việc với tài liệu và công cụ của tổ chức, và mọi hành động đi qua quy tắc của bạn — bên trong vẫn dùng được model của các hãng đó.") },
    { q: t("Dữ liệu của tôi nằm ở đâu?"), a: t("Trên máy chủ Copilot của tổ chức bạn. Nội dung chỉ đi tới model bạn chọn để trả lời.") },
    { q: t("Có cần API key không?"), a: t("Không bắt buộc: hệ thống có model mặc định. Bạn có thể thêm key riêng hoặc nối gói GitHub Copilot.") },
    { q: t("Trợ lý có tự ý làm gì không?"), a: t("Không. Công cụ có tác động luôn qua quy tắc của workspace và chờ người duyệt.") },
    { q: t("Dùng được trên điện thoại?"), a: t("Có, giao diện Chat co giãn tới màn hình nhỏ; hỗ trợ tiếng Việt và tiếng Anh.") },
  ];
  return (
    <section className="site py-24">
      <div className="mx-auto max-w-3xl">
        <Head center eyebrow={t("Hỏi đáp")} title={t("Câu hỏi thường gặp")} />
        <div className="divide-y divide-line border-y border-line" data-stagger>
          {qa.map((x) => (
            <details key={x.q} className="group">
              <summary className="flex cursor-pointer list-none items-center justify-between gap-3 py-5 font-medium transition-colors hover:text-fg-muted">{x.q}<ChevronDown size={18} className="shrink-0 text-fg-subtle transition-transform group-open:rotate-180" /></summary>
              <p className="pb-5 text-sm leading-relaxed text-fg-muted">{x.a}</p>
            </details>
          ))}
        </div>
      </div>
    </section>
  );
}

function FinalCta() {
  return (
    <section className="relative">
      <div aria-hidden className="pointer-events-none absolute inset-x-0 bottom-0 h-96 bg-[radial-gradient(44rem_18rem_at_50%_100%,color-mix(in_oklab,var(--t-primary)_14%,transparent),transparent_70%)]" />
      <div className="site relative max-w-3xl py-32 text-center">
        <h2 className="display text-balance" data-words aria-label={t("Đặt câu hỏi đầu tiên.")}><Words text={t("Đặt câu hỏi đầu tiên.")} /></h2>
        <p className="mt-5 text-fg-muted" data-rise>{t("Đăng nhập bằng tài khoản của tổ chức, hoặc tạo tài khoản mới nếu máy chủ mở đăng ký.")}</p>
        <div className="mt-9 flex flex-wrap justify-center gap-3" data-rise>
          <a href="/chat/" className="btn-l btn-solid">{t("Mở Chat")} <ArrowRight size={16} /></a>
          <a href="/chat/?signup=1" className="btn-l btn-line">{t("Tạo tài khoản")}</a>
        </div>
      </div>
    </section>
  );
}
