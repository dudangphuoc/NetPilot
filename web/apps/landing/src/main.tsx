import { lazy, StrictMode, Suspense, useEffect } from "react";
import { createRoot } from "react-dom/client";
import { QueryClient, QueryClientProvider } from "@tanstack/react-query";
import { I18nRoot, t, useLanguage } from "@copilot/ui";
import "../../../packages/ui/src/index.css";
import "./landing.css";
import { Landing } from "./Landing";

const Guide = lazy(() => import("./Guide").then((m) => ({ default: m.Guide })));

function Page() {
  const lang = useLanguage();
  const guide = location.pathname.startsWith("/guide");
  useEffect(() => {
    document.documentElement.lang = lang;
    document.title = guide ? t("Hướng dẫn dùng Chat — Copilot") : t("Copilot — Trợ lý AI và quản lý task cho đội bạn");
    document.querySelector('meta[name="description"]')?.setAttribute("content",
      t("Copilot Chat là trợ lý AI có tri thức, công cụ và agent; Copilot Task quản lý sprint, Jira, PR, release, báo cáo PDF và thống kê — tự host, dùng model bạn chọn."));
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
