import { useEffect, useRef, useState } from "react";
import { cx, t } from "@copilot/ui";
import { reduced } from "./motion";

export type Flow = { chat: number; mcp: number; models: number; knowledge: number };
type Box = { x: number; y: number; w: number; h: number; title: string; sub: string; extra?: string; core?: boolean };
type Edge = { d: string; level: number };
type Layout = { view: string; boxes: Box[]; edges: Edge[]; className: string };

export function level(n: number): number {
  return n <= 0 ? 0 : n < 50 ? 1 : n < 500 ? 2 : 3;
}

export function StatusMap({ state, latencyMs, flow }: { state: "loading" | "up" | "down"; latencyMs?: number; flow: Flow }) {
  const box = useRef<HTMLDivElement>(null);
  const [live, setLive] = useState(false);
  const [calm] = useState(reduced);

  useEffect(() => {
    const el = box.current;
    if (!el) return;
    const io = new IntersectionObserver(([e]) => setLive(e.isIntersecting), { threshold: 0.15 });
    io.observe(el);
    return () => io.disconnect();
  }, []);

  const api = latencyMs === undefined ? "API —" : `API ${latencyMs} ms`;
  const names = {
    chat: { title: "Chat", sub: t("Trình duyệt của đội bạn") },
    mcp: { title: "MCP", sub: "Claude Code · Codex" },
    core: { title: "Copilot", sub: api, extra: t("quy tắc · nhật ký") },
    models: { title: "Model", sub: "Ollama · OpenAI · …" },
    knowledge: { title: t("Tri thức"), sub: "Postgres · pgvector" },
  };
  const wide: Layout = {
    view: "0 0 720 184", className: "hidden md:block mx-auto w-full max-w-[880px]",
    boxes: [
      { x: 0, y: 8, w: 176, h: 56, ...names.chat }, { x: 0, y: 120, w: 176, h: 56, ...names.mcp },
      { x: 272, y: 56, w: 176, h: 72, core: true, ...names.core },
      { x: 544, y: 8, w: 176, h: 56, ...names.models }, { x: 544, y: 120, w: 176, h: 56, ...names.knowledge },
    ],
    edges: [
      { d: "M176 36 C224 36 224 80 272 80", level: flow.chat }, { d: "M176 148 C224 148 224 104 272 104", level: flow.mcp },
      { d: "M448 80 C496 80 496 36 544 36", level: flow.models }, { d: "M448 104 C496 104 496 148 544 148", level: flow.knowledge },
    ],
  };
  const tall: Layout = {
    view: "0 0 280 392", className: "md:hidden mx-auto w-full max-w-[340px]",
    boxes: [
      { x: 0, y: 0, w: 134, h: 56, ...names.chat }, { x: 146, y: 0, w: 134, h: 56, ...names.mcp },
      { x: 50, y: 160, w: 180, h: 72, core: true, ...names.core },
      { x: 0, y: 336, w: 134, h: 56, ...names.models }, { x: 146, y: 336, w: 134, h: 56, ...names.knowledge },
    ],
    edges: [
      { d: "M67 56 C67 108 115 108 115 160", level: flow.chat }, { d: "M213 56 C213 108 165 108 165 160", level: flow.mcp },
      { d: "M115 232 C115 284 67 284 67 336", level: flow.models }, { d: "M165 232 C165 284 213 284 213 336", level: flow.knowledge },
    ],
  };

  return (
    <div ref={box} className={cx("mb-6 rounded-md border border-line bg-bg/40 px-3 py-5 sm:px-6", live && "flow-live")}>
      {[wide, tall].map((l) => (
        <svg key={l.view} viewBox={l.view} className={cx(l.className, "h-auto overflow-visible")} role="img" aria-label={t("Sơ đồ hệ thống: Chat và MCP đi qua Copilot tới model và kho tri thức")}>
          {l.edges.map((e, i) => (
            <g key={i}>
              <path d={e.d} fill="none" strokeWidth={1.5} strokeDasharray={state === "up" && e.level ? undefined : "3 4"}
                className={state === "down" ? "stroke-danger/60" : "stroke-line"} />
              {state === "up" && e.level > 0 && (calm
                ? <path d={e.d} fill="none" strokeWidth={1.5} className="stroke-accent/50" />
                : <path d={e.d} fill="none" strokeWidth={2} strokeLinecap="round" pathLength={100} className="flow stroke-accent"
                    strokeDasharray={`6 ${100 / e.level - 6}`} style={{ ["--p" as string]: 100 / e.level, animationDelay: `${-i * 0.37}s` }} />)}
            </g>
          ))}
          {l.boxes.map((b) => (
            <g key={b.title}>
              <rect x={b.x + 0.75} y={b.y + 0.75} width={b.w - 1.5} height={b.h - 1.5} rx={8}
                className={cx("fill-surface", b.core ? (state === "down" ? "stroke-danger/70" : "stroke-accent/70") : "stroke-line")} strokeWidth={1.5} />
              {b.core && (
                <g transform={`translate(${b.x + b.w - 18} ${b.y + 18})`}>
                  {state === "up" && !calm && <circle r={4} className="ping fill-success" />}
                  <circle r={4} className={state === "up" ? "fill-success" : state === "down" ? "fill-danger" : "fill-fg-subtle"} />
                </g>
              )}
              <text x={b.x + 14} y={b.y + 24} fontSize={13} fontWeight={500} className="fill-fg">{b.title}</text>
              <text x={b.x + 14} y={b.y + 42} fontSize={11} className={cx("fill-fg-muted", b.core && "font-mono")}>{b.sub}</text>
              {b.extra && <text x={b.x + 14} y={b.y + 59} fontSize={10.5} className="fill-fg-subtle">{b.extra}</text>}
            </g>
          ))}
        </svg>
      ))}
      <p className="mt-4 text-center text-[11px] text-fg-subtle">
        {state === "down" ? t("Không đo được máy chủ lúc này.") : t("Xung chạy theo hoạt động 24 giờ qua; đường đứt là chưa có lưu lượng.")}
      </p>
    </div>
  );
}
