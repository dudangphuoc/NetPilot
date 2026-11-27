import { StrictMode } from "react";
import { createRoot } from "react-dom/client";
import { QueryClient, QueryClientProvider } from "@tanstack/react-query";
import { I18nRoot } from "@copilot/ui";
import "../../../packages/ui/src/index.css";
import "./landing.css";
import { Landing } from "./Landing";
import { Guide } from "./Guide";

/** "/" is the product page, "/guide" the Chat guide (cookbook 30/03); both served by copilot-server. */
const queries = new QueryClient({ defaultOptions: { queries: { retry: 1, refetchOnWindowFocus: false } } });
createRoot(document.getElementById("root")!).render(
  <StrictMode>
    <QueryClientProvider client={queries}>
      <I18nRoot>{location.pathname.startsWith("/guide") ? <Guide /> : <Landing />}</I18nRoot>
    </QueryClientProvider>
  </StrictMode>,
);
