import { useEffect, useMemo, useRef, useState } from "react";
import { useQuery } from "@tanstack/react-query";
import { api, errorMessage } from "@copilot/client";
import { ErrorBox, PageHeader, t } from "@copilot/ui";
import { Board, type BoardHandle } from "./flow/Board";
import type { Chip, Link } from "./flow/pcb";

const A = {
  sky: ["#5fa8e0", "#0b1a26", "rgba(95,168,224,0.45)"], green: ["#5fb85f", "#052105", "rgba(95,184,95,0.45)"], purple: ["#8b5cf6", "#f3ecff", "rgba(139,92,246,0.45)"],
  cyan: ["#54c3c6", "#04211f", "rgba(84,195,198,0.45)"], orange: ["#e2913f", "#26140a", "rgba(226,145,63,0.45)"], rose: ["#dd8fa1", "#2a0f16", "rgba(221,143,161,0.45)"],
  teal: ["#4fbfae", "#04211c", "rgba(79,191,174,0.45)"], yellow: ["#d6d64f", "#22220a", "rgba(214,214,79,0.45)"], slate: ["#98a3b0", "#141a22", "rgba(152,163,176,0.4)"],
  indigo: ["#7c83e8", "#f0f1ff", "rgba(124,131,232,0.45)"],
} as const;
const chip = (id: string, x: number, y: number, w: number, h: number, label: string, sub: string, a: keyof typeof A): Chip =>
  ({ id, x, y, w, h, label, sub, fill: A[a][0], text: A[a][1], glow: A[a][2] });

function boardOf(): { chips: Chip[]; links: Link[] } {
  const chips = [
    chip("chatbox", 30, 120, 140, 50, "Chatbox", "gRPC-Web", "sky"),
    chip("devtools", 30, 220, 140, 50, "Admin Dashboard", "gRPC-Web", "sky"),
    chip("apikey", 30, 320, 140, 50, "API / SDK", "cpk_ key", "slate"),
    chip("node", 250, 150, 170, 110, "Copilot node", t("API · auth · governance"), "green"),
    chip("queue", 250, 330, 170, 52, "runs.queue", "SKIP LOCKED", "teal"),
    chip("expert", 500, 150, 170, 110, t("Chuyên gia"), "AgentLoop · plugin", "purple"),
    chip("runner", 500, 30, 170, 52, "MAF runner", "JIT · plugin.v1", "indigo"),
    chip("worker", 500, 400, 170, 52, "Knowledge worker", "extract · chunk", "rose"),
    chip("model", 790, 20, 170, 46, "Model", "qwen3 · BYOK", "orange"),
    chip("sandbox", 790, 96, 170, 46, "Sandbox", t("file · report · biểu đồ"), "cyan"),
    chip("vision", 790, 172, 170, 46, "Vision", "qwen2.5vl", "teal"),
    chip("kdb", 790, 248, 170, 46, t("Tri thức"), "pgvector + AGE", "rose"),
    chip("embed", 790, 330, 170, 46, "Embedding", "bge-m3 · 1024", "orange"),
    chip("pg", 790, 430, 170, 56, "Postgres", t("run · sự kiện · file"), "yellow"),
  ];
  const n = (v: number) => (v ? String(v) : "");
  const links: Link[] = [
    { id: "chat-node", from: "chatbox", to: "node", out: "E", in: "W", counter: "runs:started", label: (v) => v ? t("{n} run", { n: v }) : "" },
    { id: "dev-node", from: "devtools", to: "node", out: "E", in: "W", label: () => "" },
    { id: "api-node", from: "apikey", to: "node", out: "E", in: "W", label: () => "" },
    { id: "node-queue", from: "node", to: "queue", out: "S", in: "N", counter: "queue:queued", label: (v) => t("{n} chờ", { n: v }) },
    { id: "queue-expert", from: "queue", to: "expert", out: "E", in: "W", mid: 448, counter: "queue:taken", label: (v) => n(v) && t("{n} đang chạy", { n: v }) },
    { id: "expert-runner", from: "expert", to: "runner", out: "N", in: "S", label: () => "RunAgent" },
    { id: "expert-model", from: "expert", to: "model", out: "E", in: "W", mid: 700, badge: true, counter: "model", label: (v, d) => v ? t("{n} lần gọi · {tok} token", { n: v, tok: Number(d || 0).toLocaleString() }) : "" },
    { id: "expert-sandbox", from: "expert", to: "sandbox", out: "E", in: "W", mid: 714, badge: true, counter: "tool:sandbox", label: (v) => n(v) },
    { id: "expert-vision", from: "expert", to: "vision", out: "E", in: "W", mid: 728, badge: true, counter: "tool:vision", label: (v) => n(v) },
    { id: "expert-kdb", from: "expert", to: "kdb", out: "E", in: "W", mid: 742, badge: true, counter: "tool:knowledge", label: (v) => v ? t("{n} tìm", { n: v }) : "" },
    { id: "node-worker", from: "node", to: "worker", out: "E", in: "W", mid: 474, counter: "knowledge:queued", label: () => "" },
    { id: "worker-embed", from: "worker", to: "embed", out: "E", in: "W", mid: 756, badge: true, counter: "knowledge:processing", label: (v) => v ? t("{n} đang nạp", { n: v }) : "" },
    { id: "worker-kdb", from: "worker", to: "kdb", out: "E", in: "W", mid: 768, badge: true, counter: "store:chunks", label: (v) => v ? t("{n} chunk", { n: v }) : "" },
    { id: "expert-pg", from: "expert", to: "pg", out: "E", in: "W", mid: 780, badge: true, counter: "store:events", label: (v) => v ? t("{n} sự kiện", { n: v }) : "" },
  ];
  return { chips, links };
}

/** How data moves through Copilot (board look borrowed from agentic's Monitoring): copper traces coloured by load
 * over the window, a particle per call counted since the previous poll; polls every 5 s while the tab is visible. */
export function DataFlow() {
  const [minutes, setMinutes] = useState(15);
  const board = useMemo(boardOf, []);
  const handle = useRef<BoardHandle>(null);
  const previous = useRef<Map<string, number> | null>(null);
  const q = useQuery({ queryKey: ["flow", minutes], queryFn: () => api.ops.getFlowStats({ minutes }), refetchInterval: 5000 });
  const values = useMemo(() => new Map((q.data?.counters ?? []).map((c) => [c.key, Number(c.value)])), [q.data]);
  const details = useMemo(() => new Map((q.data?.counters ?? []).map((c) => [c.key, c.detail])), [q.data]);

  useEffect(() => {
    if (!q.data) return;
    const before = previous.current;
    previous.current = values;
    if (!before) return;
    for (const link of board.links) {
      if (!link.counter) continue;
      const delta = (values.get(link.counter) ?? 0) - (before.get(link.counter) ?? 0);
      if (delta > 0) handle.current?.spawn(link.id, Math.ceil(Math.log2(1 + delta)));
    }
  }, [values, q.data, board]);

  const stat = (k: string) => values.get(k) ?? 0;
  return (
    <>
      <PageHeader title={t("Dòng dữ liệu")} actions={<select className="input w-auto" value={minutes} onChange={(e) => { previous.current = null; setMinutes(Number(e.target.value)); }}>
        {[5, 15, 60, 1440].map((m) => <option key={m} value={m}>{t("{n} phút qua", { n: m })}</option>)}</select>}>
        {t("Đường đồng sáng theo tải trong khoảng đã chọn; mỗi lời gọi mới chạy một hạt dọc đường. Làm mới mỗi 5 giây khi tab đang mở.")}
      </PageHeader>
      <ErrorBox error={q.error ? errorMessage(q.error) : null} />
      <Board ref={handle} chips={board.chips} links={board.links} values={values} details={details} minutes={minutes} />
      <div className="mt-4 grid gap-3 sm:grid-cols-3 lg:grid-cols-6">
        {([["runs:running", t("Run đang chạy")], ["runs:suspended", t("Chờ duyệt")], ["approvals:pending", t("Duyệt treo")], ["store:files", t("File")],
          ["store:chunks", "Chunk / vector"], ["store:graph", t("Thực thể graph")]] as const).map(([k, label]) => (
          <div key={k} className="card"><div className="text-xs text-fg-muted">{label}</div><div className="mt-1 text-xl font-semibold tabular-nums">{stat(k).toLocaleString()}</div>
            {k === "store:graph" && <div className="text-xs text-fg-subtle">{t("{n} quan hệ", { n: details.get(k) ?? 0 })}</div>}
            {k === "store:files" && <div className="text-xs text-fg-subtle">{(Number(details.get(k) ?? 0) / 1048576).toFixed(1)} MB</div>}</div>
        ))}
      </div>
    </>
  );
}
