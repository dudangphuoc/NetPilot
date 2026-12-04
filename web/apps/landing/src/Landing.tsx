import { useLayoutEffect, useRef } from "react";
import { ArrowRight, ChevronDown, Terminal } from "lucide-react";
import { DotField, t } from "@copilot/ui";
import { Footer, Nav } from "./Chrome";
import { Hero } from "./Hero";
import { Features } from "./Features";
import { How, Security } from "./How";
import { Maker } from "./Maker";
import { McpFlow } from "./McpFlow";
import { animate } from "./motion";
import { Head, chatHref, taskHref } from "./Parts";
import { ChatProduct, TaskProduct } from "./Products";
import { Status } from "./Status";
import { Words } from "./Words";

const works = ["Ollama", "DeepSeek", "OpenAI", "Anthropic", "Gemini", "OpenRouter", "GitHub Copilot", "Claude Code", "Codex", "Antigravity", "Jira", "GitHub", "PostgreSQL", "pgvector"];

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
        <Features />
        <ChatProduct />
        <TaskProduct />
        <Mcp />
        <How />
        <Security />
        <section id="status" className="site scroll-mt-24 py-20 md:py-24">
          <Head eyebrow={t("Trực tiếp")} title={t("Hệ thống, ngay lúc này.")} text={t("Đo trực tiếp từ máy chủ này mỗi phút. Không có tên người dùng, không có nội dung hội thoại.")} />
          <Status />
        </section>
        <Maker />
        <Faq />
      </div>
      <FinalCta />
      <Footer />
    </div>
  );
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

function Mcp() {
  return (
    <section id="mcp" className="site scroll-mt-24 py-20 md:py-24">
      <div className="lcard grid items-center gap-10 overflow-hidden p-7 sm:p-12 lg:grid-cols-2" data-rise>
        <div className="min-w-0">
          <div className="eyebrow">MCP</div>
          <h2 className="mt-4 text-3xl font-medium tracking-[-0.03em] sm:text-4xl" data-words aria-label={t("Dùng từ Claude Code, Codex, Antigravity")}><Words text={t("Dùng từ Claude Code, Codex, Antigravity")} /></h2>
          <p className="mt-4 text-fg-muted">{t("Đã quen app của hãng? Giữ nguyên. App đó chạy model bằng gói của bạn, còn Copilot cung cấp công cụ, tri thức và task của workspace — vẫn qua quy tắc, vẫn ghi lại từng lời gọi.")}</p>
          <a href="/guide" className="mt-6 inline-flex items-center gap-1 text-sm text-fg underline decoration-line underline-offset-4 transition-colors hover:decoration-fg">{t("Cách kết nối")} <ArrowRight size={14} /></a>
          <pre className="mt-8 overflow-x-auto rounded-md border border-line bg-bg p-4 font-mono text-[11px] leading-relaxed text-fg-muted">
            <span className="text-fg-subtle"><Terminal size={12} className="mr-1 inline" />claude code</span>{"\n"}
            <span className="text-success">$</span> claude mcp add --transport http copilot \{"\n"}
            {"    https:" + "//api.<domain>/mcp \\\n"}
            {"    "}--header "Authorization: Bearer cpk_…"{"\n\n"}
            <span className="text-fg-subtle">{t("# key tạo trong Chat → Key của tôi")}</span>
          </pre>
        </div>
        <McpFlow />
      </div>
    </section>
  );
}

function Faq() {
  const qa = [
    { q: t("Copilot khác ChatGPT hay Claude ở điểm nào?"), a: t("Những app đó chạy trên hạ tầng của hãng. Copilot chạy trên máy chủ của bạn, làm việc với tài liệu và công cụ của tổ chức, và mọi hành động đi qua quy tắc của bạn — bên trong vẫn dùng được model của các hãng đó.") },
    { q: t("Dữ liệu của tôi nằm ở đâu?"), a: t("Trên máy chủ Copilot của tổ chức bạn. Nội dung chỉ đi tới model bạn chọn để trả lời.") },
    { q: t("Task có cần Jira hay GitHub không?"), a: t("Không. Task dùng được một mình; nếu đội đang dùng Jira hoặc GitHub thì nối vào để nhập issue, gắn PR và merge ngay trong task.") },
    { q: t("Task có cần ai bật trước không?"), a: t("Không. Task bật sẵn cho mọi workspace: vào trang Task là tạo được sprint và task. Quản trị task của workspace tắt hoặc bật lại từng phần (Jira, GitHub, lịch sử và release, báo cáo, thống kê) ở trang Cài đặt.") },
    { q: t("Có cần API key không?"), a: t("Không bắt buộc: hệ thống có model mặc định. Bạn có thể thêm key riêng hoặc nối gói GitHub Copilot.") },
    { q: t("Trợ lý có tự ý làm gì không?"), a: t("Không. Công cụ có tác động luôn qua quy tắc của workspace và chờ người duyệt.") },
  ];
  return (
    <section id="faq" className="site scroll-mt-24 py-20 md:py-24">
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
        <h2 className="display text-balance" data-words aria-label={t("Bắt đầu với Chat hoặc Task.")}><Words text={t("Bắt đầu với Chat hoặc Task.")} /></h2>
        <p className="mt-5 text-fg-muted" data-rise>{t("Đăng nhập bằng tài khoản của tổ chức, hoặc tạo tài khoản mới nếu máy chủ mở đăng ký.")}</p>
        <div className="mt-9 flex flex-col justify-center gap-3 sm:flex-row" data-rise>
          <a href={chatHref} data-cta="final-chat" className="btn-l btn-solid">{t("Mở chat")} <ArrowRight size={16} /></a>
          <a href={taskHref} data-cta="final-task" className="btn-l btn-line">{t("Mở task")} <ArrowRight size={16} /></a>
        </div>
        <a href="/chat/?signup=1" className="mt-6 inline-flex text-sm text-fg-muted underline decoration-line underline-offset-4 transition-colors hover:text-fg" data-rise>{t("Tạo tài khoản")}</a>
      </div>
    </section>
  );
}
