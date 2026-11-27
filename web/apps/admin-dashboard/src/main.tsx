import { I18nRoot } from "@copilot/ui";
import { StrictMode } from "react";
import { createRoot } from "react-dom/client";
import { QueryClient, QueryClientProvider } from "@tanstack/react-query";
import { RouterProvider } from "@tanstack/react-router";
import "../../../packages/ui/src/index.css";
import { router } from "./router";

const queries = new QueryClient({ defaultOptions: { queries: { retry: 1, refetchOnWindowFocus: false } } });

createRoot(document.getElementById("root")!).render(
  <StrictMode>
    <I18nRoot><QueryClientProvider client={queries}>
      <RouterProvider router={router} />
    </QueryClientProvider></I18nRoot>
  </StrictMode>,
);
