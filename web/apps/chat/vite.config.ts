import { defineConfig } from "vite";
import react from "@vitejs/plugin-react";
import tailwindcss from "@tailwindcss/vite";
import { fileURLToPath } from "node:url";

// Chatbox is served by copilot-server at /chat (and <domain>/ redirects there). Output goes straight into the
// server's wwwroot. Dev: `npm run dev:chat` proxies gRPC-Web to COPILOT_API (same-origin cookie stays valid).
const root = fileURLToPath(new URL(".", import.meta.url));
const api = process.env.COPILOT_API ?? "http://127.0.0.1:5199";
export default defineConfig({
  root,
  base: "/chat/",
  publicDir: fileURLToPath(new URL("../../packages/ui/public", import.meta.url)), // favicon.svg (C-47 logo)
  plugins: [react(), tailwindcss()],
  resolve: {
    alias: {
      "@copilot/client": fileURLToPath(new URL("../../packages/client/src/index.ts", import.meta.url)),
      "@copilot/ui": fileURLToPath(new URL("../../packages/ui/src/index.tsx", import.meta.url)),
    },
  },
  build: { outDir: fileURLToPath(new URL("../../../src/Hosts/Copilot.Server/wwwroot/chat", import.meta.url)), emptyOutDir: true },
  server: { port: 5175, proxy: { "/copilot.v1.": { target: api, changeOrigin: false } } },
});
