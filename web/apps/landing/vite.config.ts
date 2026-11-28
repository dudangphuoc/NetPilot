import { defineConfig } from "vite";
import react from "@vitejs/plugin-react";
import tailwindcss from "@tailwindcss/vite";
import { fileURLToPath } from "node:url";

// Landing page, served by copilot-server at "/" and "/guide" (assets under /landing/). The Chat guide is the cookbook
// file cookbook/30-ui/03-huong-dan-chat.md, imported as text: one source for the docs and the page.
const root = fileURLToPath(new URL(".", import.meta.url));
const api = process.env.COPILOT_API ?? "http://127.0.0.1:5199";
export default defineConfig({
  root,
  base: "/landing/",
  publicDir: fileURLToPath(new URL("../../packages/ui/public", import.meta.url)), // favicon.svg (C-47 logo)
  plugins: [react(), tailwindcss()],
  resolve: {
    alias: {
      "@copilot/client": fileURLToPath(new URL("../../packages/client/src/index.ts", import.meta.url)),
      "@copilot/ui": fileURLToPath(new URL("../../packages/ui/src/index.tsx", import.meta.url)),
      "@cookbook": fileURLToPath(new URL("../../../cookbook", import.meta.url)),
    },
  },
  build: { outDir: fileURLToPath(new URL("../../../src/Hosts/Copilot.Server/wwwroot/landing", import.meta.url)), emptyOutDir: true },
  server: { port: 5176, fs: { allow: ["../../.."] }, proxy: { "/copilot.v1.": { target: api, changeOrigin: true } } },
});
