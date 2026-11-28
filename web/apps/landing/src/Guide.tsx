import { useLayoutEffect, useRef } from "react";
import ReactMarkdown from "react-markdown";
import remarkGfm from "remark-gfm";
import { ArrowRight } from "lucide-react";
import { DotField, t, useLanguage } from "@copilot/ui";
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
    <div ref={root} className="landing isolate min-h-full">
      <DotField fixed className="-z-10 [mask-image:linear-gradient(to_bottom,black,transparent_70%)]" />
      <Nav />
      <main className="relative mx-auto max-w-3xl px-6 pb-16 pt-32">
        <div className="eyebrow" data-intro-fade>{t("Hướng dẫn")}</div>
        <h1 className="heading mb-8 mt-4" data-intro-fade>{t("Dùng Chat của Copilot")}</h1>
        <article className="guide" data-rise><ReactMarkdown remarkPlugins={[remarkGfm]}>{body}</ReactMarkdown></article>
        <a href="/chat/" className="btn-l btn-solid mt-10">{t("Mở Chat")} <ArrowRight size={16} /></a>
      </main>
      <Footer />
    </div>
  );
}
