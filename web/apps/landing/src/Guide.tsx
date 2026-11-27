import ReactMarkdown from "react-markdown";
import remarkGfm from "remark-gfm";
import { ArrowRight } from "lucide-react";
import { t } from "@copilot/ui";
import guide from "../../../../cookbook/30-ui/03-huong-dan-chat.md?raw";
import { Footer, Nav } from "./Chrome";

/** The Chat guide: cookbook 30/03 rendered as is (Vietnamese; no raw HTML, links open as plain links). */
export function Guide() {
  const body = guide.replace(/^# .*\n/, "");
  return (
    <div className="min-h-full bg-bg text-fg">
      <Nav />
      <main className="mx-auto max-w-3xl px-4 py-12">
        <p className="text-sm font-medium text-primary">{t("Hướng dẫn")}</p>
        <h1 className="mb-6 text-3xl font-bold sm:text-4xl">{t("Dùng Chat của Copilot")}</h1>
        <article className="guide"><ReactMarkdown remarkPlugins={[remarkGfm]}>{body}</ReactMarkdown></article>
        <a href="/chat/" className="btn-primary mt-10 inline-flex items-center gap-2 px-4 py-2">{t("Mở Chat")} <ArrowRight size={16} /></a>
      </main>
      <Footer />
    </div>
  );
}
