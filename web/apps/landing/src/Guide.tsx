import { useLayoutEffect, useRef } from "react";
import ReactMarkdown from "react-markdown";
import remarkGfm from "remark-gfm";
import { ArrowRight } from "lucide-react";
import { t, useLanguage } from "@copilot/ui";
import vi from "../../../../cookbook/30-ui/03-huong-dan-chat.md?raw";
import en from "../../../../cookbook/30-ui/03-huong-dan-chat.en.md?raw";
import { Footer, Nav } from "./Chrome";
import { animate } from "./motion";

/** The Chat guide: cookbook 30/03 (Vietnamese) or its English twin, rendered without raw HTML. */
export function Guide() {
  const root = useRef<HTMLDivElement>(null);
  const body = (useLanguage() === "en" ? en : vi).replace(/^# .*\n/, "");
  useLayoutEffect(() => (root.current ? animate(root.current) : undefined), []);
  return (
    <div ref={root} className="landing min-h-full">
      <Nav />
      <main className="relative mx-auto max-w-3xl px-4 pb-16 pt-32">
        <div className="orb orb-a -top-20 left-1/2 h-64 w-[36rem] -translate-x-1/2 opacity-60" />
        <span className="tag relative" data-intro-fade>{t("Hướng dẫn")}</span>
        <h1 className="relative mb-8 mt-4 text-4xl font-medium tracking-tight sm:text-5xl" data-intro-fade>{t("Dùng Chat của Copilot")}</h1>
        <article className="guide relative" data-rise><ReactMarkdown remarkPlugins={[remarkGfm]}>{body}</ReactMarkdown></article>
        <a href="/chat/" className="pill pill-primary mt-10">{t("Mở Chat")} <ArrowRight size={16} /></a>
      </main>
      <Footer />
    </div>
  );
}
