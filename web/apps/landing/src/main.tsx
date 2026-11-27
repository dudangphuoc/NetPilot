import { lazy, StrictMode, Suspense, useEffect } from "react";
import { createRoot } from "react-dom/client";
import { QueryClient, QueryClientProvider } from "@tanstack/react-query";
import { I18nRoot, t, useLanguage } from "@copilot/ui";
import "../../../packages/ui/src/index.css";
import "./landing.css";
import { Landing } from "./Landing";

const Guide = lazy(() => import("./Guide").then((m) => ({ default: m.Guide })));

/** "/" is the product page, "/guide" the Chat guide (cookbook 30/03); both served by copilot-server. The tab title,
 * description and html lang follow the chosen language. */
function Page() {
  const lang = useLanguage();
  const guide = location.pathname.startsWith("/guide");
  useEffect(() => {
    document.documentElement.lang = lang;
    document.title = guide ? t("Hướng dẫn dùng Chat — Copilot") : t("Copilot — Trợ lý AI tự host cho đội của bạn");
    document.querySelector('meta[name="description"]')?.setAttribute("content",
      t("Copilot: nền tảng agent AI tự host — chat với tài liệu, công cụ có quy tắc và người duyệt, dùng key hoặc gói của riêng bạn."));
  }, [lang, guide]);
  return guide ? <Suspense fallback={null}><Guide key={lang} /></Suspense> : <Landing key={lang} />;
}

const queries = new QueryClient({ defaultOptions: { queries: { retry: 1, refetchOnWindowFocus: false } } });
createRoot(document.getElementById("root")!).render(
  <StrictMode>
    <QueryClientProvider client={queries}>
      <I18nRoot><Page /></I18nRoot>
    </QueryClientProvider>
  </StrictMode>,
);
