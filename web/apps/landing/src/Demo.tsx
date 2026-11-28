import { useEffect, useRef, useState, type ReactNode } from "react";
import { ArrowUp, BarChart3, Check, FileText, Library, Loader2, RotateCcw, ShieldCheck, X } from "lucide-react";
import { LogoMark, cx, locale, t } from "@copilot/ui";
import { reduced } from "./motion";

/** Hero demo (C-47, replaces the static app picture): three short scenes played like a real Chat session — the
 * question is typed, tools run, the answer streams, the run's trace fills in on the right. The approval scene waits
 * for the visitor's click (approve or reject change the ending). Scenes autoplay one after another until the visitor
 * touches the demo; playback pauses while the demo is off screen or the tab is hidden. */

type State = "run" | "ok" | "no" | "wait";
type Item =
  | { id: number; kind: "user"; text: string; shown: number }
  | { id: number; kind: "tool"; name: string; args: string; ms: number; state: State }
  | { id: number; kind: "answer"; text: string; shown: number; cite?: string }
  | { id: number; kind: "approval"; tool: string; args: string; state: State; auto: boolean }
  | { id: number; kind: "chart"; values: number[]; labels: string[] };
type Span = { id: number; name: string; ms: number; state: State };
type Frame = { items: Item[]; spans: Span[]; done: boolean };

class Stopped extends Error {}

/** What a scene can do; every await honours pause (off screen) and stop (scene changed). */
type Player = {
  wait: (ms: number) => Promise<void>;
  say: (text: string) => Promise<void>;
  span: (name: string, ms: number) => Promise<void>;
  tool: (name: string, args: string, ms: number) => Promise<void>;
  answer: (text: string, cite?: string) => Promise<void>;
  approve: (tool: string, args: string) => Promise<boolean>;
  chart: (values: number[], labels: string[]) => Promise<void>;
};

type Scene = { key: string; tab: string; thread: string; icon: ReactNode; cost: string; play: (p: Player) => Promise<void> };

function scenes(): Scene[] {
  return [
    {
      key: "docs", tab: t("Hỏi tài liệu"), thread: t("Phụ cấp công tác Nhật"), icon: <Library size={13} />, cost: "$0.0021",
      play: async (p) => {
        await p.say(t("Đi công tác Nhật 5 ngày được phụ cấp bao nhiêu? Ai duyệt?"));
        await p.span("model_call", 1100);
        await p.tool("knowledge_search", t("query: \"công tác phí Nhật Bản\""), 600);
        await p.answer(t("300 USD — 60 USD mỗi ngày × 5 ngày; khách sạn thanh toán riêng. Chuyến đi nước ngoài cần Giám đốc duyệt."), t("Quy chế công tác phí, mục 4.2"));
      },
    },
    {
      key: "act", tab: t("Làm có người duyệt"), thread: t("Đóng ticket T-12"), icon: <ShieldCheck size={13} />, cost: "$0.0014",
      play: async (p) => {
        await p.say(t("Đóng ticket T-12 và báo cho khách hàng."));
        await p.span("model_call", 900);
        const ok = await p.approve("ticket_close", "id: \"T-12\", notify: true");
        if (ok) {
          await p.tool("ticket_close", "id: \"T-12\"", 300);
          await p.answer(t("Xong. T-12 đã đóng và khách hàng đã nhận email xác nhận."));
        } else {
          await p.answer(t("Đã dừng — T-12 vẫn mở, chưa có gì được gửi đi. Bạn muốn mình soạn thư trả lời để xem trước không?"));
        }
      },
    },
    {
      key: "data", tab: t("Phân tích số liệu"), thread: t("Doanh thu 6 tháng"), icon: <BarChart3 size={13} />, cost: "$0.0018",
      play: async (p) => {
        await p.say(t("Vẽ biểu đồ doanh thu 6 tháng: 120, 135, 150, 142, 170, 220."));
        await p.span("model_call", 800);
        await p.tool("chart_create", "type: \"bar\", points: 6", 700);
        await p.chart([120, 135, 150, 142, 170, 220], [t("T1"), t("T2"), t("T3"), t("T4"), t("T5"), t("T6")]);
        await p.answer(t("Doanh thu tăng 83% từ tháng 1 đến tháng 6; tháng 6 tăng mạnh nhất (+29%). Tháng 4 là tháng duy nhất giảm."));
      },
    },
  ];
}

const AUTO_APPROVE_MS = 5000;
const NEXT_SCENE_MS = 4500;

export function Demo() {
  const [list] = useState(scenes);
  const [scene, setScene] = useState(0);
  const [nonce, setNonce] = useState(0);
  const [frame, setFrame] = useState<Frame>({ items: [], spans: [], done: false });
  const [auto, setAuto] = useState(true);
  const [visible, setVisible] = useState(false);
  const autoRef = useRef(true);
  const visibleRef = useRef(false);
  const decision = useRef<boolean | null>(null);
  const box = useRef<HTMLDivElement>(null);
  autoRef.current = auto;

  useEffect(() => {
    const el = box.current;
    if (!el) return;
    const update = (inView: boolean) => { visibleRef.current = inView && !document.hidden; setVisible(visibleRef.current); };
    let inView = false;
    const io = new IntersectionObserver(([e]) => { inView = e.isIntersecting; update(inView); }, { threshold: 0.2 });
    io.observe(el);
    const onVis = () => update(inView);
    document.addEventListener("visibilitychange", onVis);
    return () => { io.disconnect(); document.removeEventListener("visibilitychange", onVis); };
  }, []);

  useEffect(() => {
    let stopped = false;
    let next = 1;
    const calm = reduced();
    decision.current = null;
    setFrame({ items: [], spans: [], done: false });
    const sleep = (ms: number) => new Promise((r) => setTimeout(r, ms));
    const wait = async (ms: number) => {
      let left = ms;
      while (left > 0) {
        await sleep(Math.min(left, 40));
        if (stopped) throw new Stopped();
        if (visibleRef.current) left -= 40;
      }
    };
    const add = (item: Item) => setFrame((f) => ({ ...f, items: [...f.items, item] }));
    const patch = (id: number, p: Partial<Item>) => setFrame((f) => ({ ...f, items: f.items.map((i) => (i.id === id ? { ...i, ...p } as Item : i)) }));
    const addSpan = (s: Span) => setFrame((f) => ({ ...f, spans: [...f.spans, s] }));
    const patchSpan = (id: number, p: Partial<Span>) => setFrame((f) => ({ ...f, spans: f.spans.map((s) => (s.id === id ? { ...s, ...p } : s)) }));

    const player: Player = {
      wait,
      say: async (text) => {
        const id = next++;
        add({ id, kind: "user", text, shown: calm ? text.length : 0 });
        if (!calm) for (let n = 2; n <= text.length + 1; n += 2) { await wait(24); patch(id, { shown: n }); }
        await wait(calm ? 500 : 350);
      },
      span: async (name, ms) => {
        const id = next++;
        addSpan({ id, name, ms, state: "run" });
        await wait(Math.min(ms, 900));
        patchSpan(id, { state: "ok" });
      },
      tool: async (name, args, ms) => {
        const id = next++;
        add({ id, kind: "tool", name, args, ms, state: "run" });
        addSpan({ id, name, ms, state: "run" });
        await wait(Math.max(ms, 650));
        patch(id, { state: "ok" }); patchSpan(id, { state: "ok" });
        await wait(250);
      },
      answer: async (text, cite) => {
        const id = next++;
        const sid = next++;
        const words = text.split(" ");
        addSpan({ id: sid, name: "model_call", ms: 300 + words.length * 70, state: "run" });
        add({ id, kind: "answer", text, shown: calm ? words.length : 0, cite });
        if (!calm) for (let n = 1; n <= words.length; n++) { await wait(42); patch(id, { shown: n }); }
        patchSpan(sid, { state: "ok" });
        await wait(300);
      },
      approve: async (tool, args) => {
        const id = next++;
        const sid = next++;
        add({ id, kind: "approval", tool, args, state: "wait", auto: autoRef.current });
        addSpan({ id: sid, name: "governance", ms: 2000, state: "wait" });
        let waited = 0;
        while (decision.current === null) {
          await wait(40);
          waited += 40;
          if (autoRef.current && waited >= AUTO_APPROVE_MS) decision.current = true;
        }
        const ok = decision.current;
        patch(id, { state: ok ? "ok" : "no" });
        patchSpan(sid, { state: ok ? "ok" : "no" });
        await wait(400);
        return ok;
      },
      chart: async (values, labels) => {
        add({ id: next++, kind: "chart", values, labels });
        await wait(900);
      },
    };

    void (async () => {
      try {
        await wait(300);
        await list[scene].play(player);
        setFrame((f) => ({ ...f, done: true }));
        if (!autoRef.current) return;
        await wait(NEXT_SCENE_MS);
        if (autoRef.current) setScene((s) => (s + 1) % list.length);
      } catch (e) {
        if (!(e instanceof Stopped)) throw e;
      }
    })();
    return () => { stopped = true; };
  }, [scene, nonce, list]);

  const pick = (i: number) => { setAuto(false); setScene(i); setNonce((n) => n + 1); };
  const decide = (ok: boolean) => { setAuto(false); decision.current = ok; };
  const current = list[scene];
  const total = frame.spans.reduce((s, x) => s + x.ms, 0);
  const waiting = frame.items.some((i) => i.kind === "approval" && i.state === "wait");

  return (
    <div ref={box} className="w-full">
      <div className="mb-4 flex justify-center px-1">
        <div className="max-w-full overflow-x-auto [scrollbar-width:none]">
          <div role="tablist" aria-label={t("Xem Copilot làm việc")} className="demo-tabs">
            {list.map((s, i) => (
              <button key={s.key} type="button" role="tab" aria-selected={i === scene} className="demo-tab" onClick={() => pick(i)}>{s.tab}</button>
            ))}
          </div>
        </div>
      </div>
      <div className="demo-window relative overflow-hidden text-left">
        <div className="flex h-10 items-center gap-2 border-b border-line px-4">
          <span className="size-2.5 rounded-full bg-line" /><span className="size-2.5 rounded-full bg-line" /><span className="size-2.5 rounded-full bg-line" />
          <span className="ml-3 truncate font-mono text-[11px] text-fg-subtle">copilot · {current.thread}</span>
          {frame.done && (
            <button type="button" onClick={() => { setAuto(false); setNonce((n) => n + 1); }} className="ml-auto inline-flex items-center gap-1.5 rounded-[4px] px-2 py-1 text-[11px] text-fg-muted transition-colors hover:bg-surface-2 hover:text-fg">
              <RotateCcw size={11} /> {t("Phát lại")}
            </button>
          )}
        </div>
        <div className="grid h-[25rem] sm:h-[27rem] md:grid-cols-[12.5rem_1fr_15rem]">
          <aside className="hidden flex-col gap-0.5 border-r border-line p-2 md:flex">
            <div className="px-2 pb-2 pt-1 text-[11px] font-medium text-fg-subtle">{t("Hội thoại")}</div>
            {list.map((s, i) => (
              <button key={s.key} type="button" onClick={() => pick(i)}
                className={cx("flex items-center gap-2 truncate rounded-[5px] px-2 py-1.5 text-left text-xs transition-colors", i === scene ? "bg-surface-2 text-fg" : "text-fg-muted hover:text-fg")}>
                <span className="shrink-0 text-fg-subtle">{s.icon}</span><span className="truncate">{s.thread}</span>
              </button>
            ))}
          </aside>
          <div className="flex min-w-0 flex-col">
            <div className="flex flex-1 flex-col justify-end gap-3 overflow-hidden p-4 sm:p-5" aria-live="polite">
              {frame.items.map((item) => <Row key={item.id} item={item} playing={visible} onDecide={decide} />)}
            </div>
            <div className="border-t border-line p-3">
              <div className="flex items-center gap-2 rounded-md border border-line bg-bg/50 py-1.5 pl-3 pr-1.5 text-sm text-fg-subtle">
                <span className="flex-1 truncate">{waiting ? t("Đang chờ bạn duyệt") : t("Hỏi Copilot…")}</span>
                <span className="grid size-7 place-items-center rounded-[5px] bg-invert text-invert-fg opacity-40"><ArrowUp size={14} /></span>
              </div>
            </div>
          </div>
          <aside className="hidden flex-col border-l border-line p-4 md:flex">
            <div className="mb-3 flex items-center justify-between text-[11px] font-medium text-fg-subtle"><span>Trace</span><span className="font-mono">{frame.spans.length ? seconds(total) : ""}</span></div>
            <div className="space-y-2.5">
              {frame.spans.map((s, i) => {
                const start = frame.spans.slice(0, i).reduce((a, x) => a + x.ms, 0);
                return (
                  <div key={s.id} className="appear">
                    <div className="flex justify-between gap-2 text-[11px]">
                      <span className={cx("truncate font-mono", s.state === "no" ? "text-danger" : "text-fg-muted")}>{s.name}</span>
                      <span className="shrink-0 text-fg-subtle">{s.state === "wait" ? t("chờ") : s.state === "no" ? t("từ chối") : seconds(s.ms)}</span>
                    </div>
                    <div className="mt-1 h-1 overflow-hidden rounded-full bg-surface-2">
                      <div className={cx("h-full rounded-full transition-[margin,width] duration-500", s.state === "wait" ? "animate-pulse bg-warning" : s.state === "no" ? "bg-danger" : s.state === "run" ? "animate-pulse bg-accent/60" : "bg-accent")}
                        style={{ marginLeft: `${total ? (start / total) * 100 : 0}%`, width: `${total ? Math.max(3, (s.ms / total) * 100) : 0}%` }} />
                    </div>
                  </div>
                );
              })}
            </div>
            {frame.done && (
              <div className="appear mt-auto space-y-1.5 rounded-md border border-line p-2.5 text-[11px] text-fg-muted">
                <div className="flex justify-between"><span>{t("Bước")}</span><span className="text-fg">{frame.spans.length}</span></div>
                <div className="flex justify-between"><span>{t("Chi phí")}</span><span className="font-mono text-fg">{current.cost}</span></div>
              </div>
            )}
          </aside>
        </div>
      </div>
    </div>
  );
}

function Row({ item, playing, onDecide }: { item: Item; playing: boolean; onDecide: (ok: boolean) => void }) {
  switch (item.kind) {
    case "user":
      return (
        <div className="appear ml-auto max-w-[85%] rounded-lg bg-surface-2 px-3.5 py-2 text-sm text-fg">
          <span className={cx(item.shown < item.text.length && "caret")}>{item.text.slice(0, item.shown)}</span>
        </div>
      );
    case "tool":
      return (
        <div className="appear flex min-w-0 items-center gap-2 text-xs text-fg-muted">
          {item.state === "run" ? <Loader2 size={13} className="spin shrink-0" /> : <Check size={13} className="shrink-0 text-success" />}
          <code className="shrink-0 rounded-[4px] bg-surface-2 px-1.5 py-0.5 font-mono text-[11px] text-fg">{item.name}</code>
          <span className="truncate font-mono text-[11px] text-fg-subtle">{item.args}</span>
          {item.state !== "run" && <span className="ml-auto shrink-0 text-fg-subtle">{seconds(item.ms)}</span>}
        </div>
      );
    case "answer": {
      const words = item.text.split(" ");
      return (
        <div className="appear flex gap-3">
          <span className="mt-0.5 shrink-0 text-fg"><LogoMark size={18} /></span>
          <div className="min-w-0 space-y-2 text-sm leading-relaxed text-fg">
            <p>{words.slice(0, item.shown).join(" ")}</p>
            {item.cite && item.shown >= words.length && <span className="chip appear"><FileText size={11} /> [1] {item.cite}</span>}
          </div>
        </div>
      );
    }
    case "approval":
      return (
        <div className="appear rounded-md border border-line bg-bg/40 p-3">
          <div className="flex items-center gap-2 text-xs font-medium">
            <ShieldCheck size={14} className={item.state === "no" ? "text-danger" : item.state === "ok" ? "text-success" : "text-warning"} />
            <span className={item.state === "wait" ? "text-warning" : "text-fg-muted"}>
              {item.state === "wait" ? t("Cần bạn duyệt") : item.state === "ok" ? t("Bạn đã duyệt") : t("Bạn đã từ chối")}
            </span>
          </div>
          <div className="mt-1.5 truncate font-mono text-[11px] text-fg-muted"><span className="text-fg">{item.tool}</span> · {item.args}</div>
          {item.state === "wait" && (
            <div className="mt-3 flex flex-wrap items-center gap-2">
              <button type="button" onClick={() => onDecide(false)} className="btn-l btn-l-sm btn-line h-7 text-xs"><X size={12} /> {t("Từ chối")}</button>
              <button type="button" onClick={() => onDecide(true)} className="btn-l btn-l-sm btn-solid relative h-7 overflow-hidden text-xs">
                <Check size={12} /> {t("Phê duyệt")}
                {item.auto && <span className="demo-progress opacity-70" style={{ animation: `grow-x ${AUTO_APPROVE_MS}ms linear both`, animationPlayState: playing ? "running" : "paused" }} />}
              </button>
              <span className="text-[11px] text-fg-subtle">{t("Thử đi — kết quả đổi theo lựa chọn của bạn.")}</span>
            </div>
          )}
        </div>
      );
    case "chart": {
      const max = Math.max(...item.values);
      return (
        <div className="appear ml-8 rounded-md border border-line p-3">
          <div className="flex h-24 items-end gap-2">
            {item.values.map((v, i) => (
              <div key={i} className="flex flex-1 flex-col items-center gap-1">
                <span className="text-[10px] text-fg-subtle">{v}</span>
                <div className="grow-y w-full rounded-t-[3px] bg-accent/80" style={{ height: `${(v / max) * 64}px`, animationDelay: `${i * 70}ms` }} />
              </div>
            ))}
          </div>
          <div className="mt-1 flex gap-2">{item.labels.map((l) => <span key={l} className="flex-1 text-center text-[10px] text-fg-subtle">{l}</span>)}</div>
        </div>
      );
    }
  }
}

function seconds(ms: number) {
  return ms < 1000 ? `${ms} ms` : `${(ms / 1000).toLocaleString(locale(), { maximumFractionDigits: 1 })} s`;
}
