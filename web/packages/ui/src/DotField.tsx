import { useEffect, useRef, type CSSProperties } from "react";

const GAP = 22;      // grid step, px (CSS layer and canvas share it)
const REACH = 150;   // pointer light radius, px
const WAVE_MS = 1300;

/** Dotted background that answers the pointer (C-47): a static CSS dot grid (free when idle) plus a canvas that only
 * draws the dots near the pointer — brighter, larger, tinted with the brand violet — and, with `ripple`, a ring that
 * runs out from a click or tap. The canvas stops drawing as soon as everything has settled, so an idle page costs
 * nothing. `active={false}` fades the whole field out (Chat: once a conversation is open the page is plain again).
 * Colours come from --dot / --dot-hi / --dot-a (index.css), so both themes and theme switches are followed. */
export function DotField({ active = true, ripple = false, fixed = false, className, style }: {
  active?: boolean; ripple?: boolean; fixed?: boolean; className?: string; style?: CSSProperties;
}) {
  const canvasRef = useRef<HTMLCanvasElement>(null);
  const activeRef = useRef(active);
  const kickRef = useRef<() => void>(() => undefined);
  activeRef.current = active;
  useEffect(() => kickRef.current(), [active]);

  useEffect(() => {
    const canvas = canvasRef.current;
    const ctx = canvas?.getContext("2d");
    if (!canvas || !ctx) return;
    const calm = matchMedia("(prefers-reduced-motion: reduce)").matches;
    let rect = canvas.getBoundingClientRect();
    let dpr = 1, cols = 0, rows = 0, raf = 0;
    let glow = new Float32Array(0);
    let px = -1e4, py = -1e4;
    const waves: { x: number; y: number; t: number }[] = [];
    let dot = [255, 255, 255], hi = [196, 181, 253], base = 0.16;

    const rgb = (v: string, fallback: number[]) => {
      const n = v.trim().split(/[\s,]+/).map(Number);
      return n.length >= 3 && n.every((x) => Number.isFinite(x)) ? n.slice(0, 3) : fallback;
    };
    const readColors = () => {
      const s = getComputedStyle(canvas);
      dot = rgb(s.getPropertyValue("--dot"), dot);
      hi = rgb(s.getPropertyValue("--dot-hi"), hi);
      base = Number.parseFloat(s.getPropertyValue("--dot-a")) || base;
    };
    const kick = () => { if (!raf) raf = requestAnimationFrame(frame); };
    kickRef.current = kick;

    const resize = () => {
      rect = canvas.getBoundingClientRect();
      dpr = Math.min(2, window.devicePixelRatio || 1);
      canvas.width = Math.max(1, Math.round(rect.width * dpr));
      canvas.height = Math.max(1, Math.round(rect.height * dpr));
      cols = Math.ceil(rect.width / GAP);
      rows = Math.ceil(rect.height / GAP);
      glow = new Float32Array(cols * rows);
      kick();
    };

    function frame(now: number) {
      raf = 0;
      ctx!.setTransform(dpr, 0, 0, dpr, 0, 0);
      ctx!.clearRect(0, 0, rect.width, rect.height);
      for (let i = waves.length - 1; i >= 0; i--) if (now - waves[i].t > WAVE_MS) waves.splice(i, 1);
      let moving = waves.length > 0;
      const lit = activeRef.current;
      for (let r = 0; r < rows; r++) {
        const y = r * GAP + GAP / 2;
        for (let c = 0; c < cols; c++) {
          const x = c * GAP + GAP / 2;
          let target = 0;
          if (lit) {
            const dx = x - px, dy = y - py, d2 = dx * dx + dy * dy;
            if (d2 < REACH * REACH) { const k = 1 - Math.sqrt(d2) / REACH; target = k * k; }
            for (const w of waves) {
              const age = (now - w.t) / WAVE_MS;
              const d = Math.hypot(x - w.x, y - w.y) - age * 520;
              const band = Math.exp(-(d * d) / 900) * (1 - age) * 0.85;
              if (band > target) target = band;
            }
          }
          const i = r * cols + c;
          const g = glow[i] + (target - glow[i]) * 0.18;
          glow[i] = Math.abs(target - g) < 0.004 ? target : g;
          if (glow[i] !== target) moving = true;
          const v = glow[i];
          if (v < 0.02) continue;
          const m = Math.min(1, v * 1.4);
          ctx!.fillStyle = `rgba(${Math.round(dot[0] + (hi[0] - dot[0]) * m)},${Math.round(dot[1] + (hi[1] - dot[1]) * m)},${Math.round(dot[2] + (hi[2] - dot[2]) * m)},${Math.min(1, base + v * 0.85)})`;
          ctx!.beginPath();
          ctx!.arc(x, y, 1 + v * 1.4, 0, Math.PI * 2);
          ctx!.fill();
        }
      }
      if (moving) kick();
    }

    const onMove = (e: PointerEvent) => {
      if (e.pointerType === "touch") return;
      px = e.clientX - rect.left; py = e.clientY - rect.top;
      kick();
    };
    const onLeave = () => { px = py = -1e4; kick(); };
    const onDown = (e: PointerEvent) => {
      if (!ripple || calm || !activeRef.current) return;
      waves.push({ x: e.clientX - rect.left, y: e.clientY - rect.top, t: performance.now() });
      if (waves.length > 4) waves.shift();
      kick();
    };
    const onScroll = () => { rect = canvas.getBoundingClientRect(); };

    readColors();
    resize();
    const sizeObserver = new ResizeObserver(resize);
    sizeObserver.observe(canvas);
    const themeObserver = new MutationObserver(() => { readColors(); kick(); });
    themeObserver.observe(document.documentElement, { attributes: true, attributeFilter: ["data-theme"] });
    window.addEventListener("pointermove", onMove, { passive: true });
    window.addEventListener("pointerdown", onDown, { passive: true });
    window.addEventListener("scroll", onScroll, { passive: true, capture: true });
    document.documentElement.addEventListener("mouseleave", onLeave);
    return () => {
      cancelAnimationFrame(raf);
      sizeObserver.disconnect();
      themeObserver.disconnect();
      window.removeEventListener("pointermove", onMove);
      window.removeEventListener("pointerdown", onDown);
      window.removeEventListener("scroll", onScroll, { capture: true });
      document.documentElement.removeEventListener("mouseleave", onLeave);
      kickRef.current = () => undefined;
    };
  }, [ripple]);

  return (
    <div aria-hidden="true" data-active={active} style={{ ...style, ["--dot-gap" as string]: `${GAP}px` }}
      className={`dot-field pointer-events-none inset-0 overflow-hidden ${fixed ? "fixed" : "absolute"} ${className ?? ""}`}>
      <div className="dot-grid absolute inset-0" />
      <canvas ref={canvasRef} className="absolute inset-0 size-full" />
    </div>
  );
}
