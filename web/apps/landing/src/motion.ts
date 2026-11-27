import { gsap } from "gsap";
import { ScrollTrigger } from "gsap/ScrollTrigger";

gsap.registerPlugin(ScrollTrigger);

/** Page motion (GSAP + ScrollTrigger), driven by data attributes so the markup stays plain React:
 * data-intro (hero, staggered on load) · data-words (words rise in) · data-scrub-words (words light up while scrolling)
 * · data-rise (fade up on enter) · data-stagger (children one by one) · data-tilt (hero app frame flattens on scroll)
 * · data-pin (pinned statements, one after another) · data-count (numbers count up) · data-bars (bars grow)
 * · data-marquee (endless row) · data-line (progress line drawn with scroll). With reduced motion (OS setting) only
 * soft fades remain and the pinned statements are laid out as a list (class "calm"); ?motion=full forces full motion. */
export function animate(root: HTMLElement): () => void {
  const forced = new URLSearchParams(location.search).get("motion") === "full";
  const mm = gsap.matchMedia();
  mm.add({ full: "(prefers-reduced-motion: no-preference)", reduce: "(prefers-reduced-motion: reduce)" }, (ctx) => {
    const full = forced || !!ctx.conditions?.full;
    root.classList.toggle("calm", !full);
    if (full) fullMotion(root); else calmMotion(root);
    return () => root.classList.remove("calm");
  });
  return () => mm.revert();
}

/** Fades only: no movement, no pinning, no endless loops. */
function calmMotion(root: HTMLElement) {
  const q = (sel: string) => gsap.utils.toArray<HTMLElement>(root.querySelectorAll(sel));
  gsap.from(q("[data-intro-fade], [data-intro]"), { opacity: 0, duration: 0.8, stagger: 0.08 });
  q("[data-rise], [data-stagger] > *, [data-words], [data-scrub-words]").forEach((el) =>
    gsap.from(el, { opacity: 0, duration: 0.8, scrollTrigger: { trigger: el, start: "top 90%" } }));
}

function fullMotion(root: HTMLElement) {
  {
    const q = <T extends Element = HTMLElement>(sel: string) => gsap.utils.toArray<T>(root.querySelectorAll(sel));

    gsap.timeline({ defaults: { ease: "power3.out" } })
      .from(q("[data-intro] .word"), { yPercent: 110, opacity: 0, duration: 0.9, stagger: 0.045 })
      .from(q("[data-intro-fade]"), { y: 16, opacity: 0, duration: 0.7, stagger: 0.08 }, "-=0.5");

    q("[data-tilt]").forEach((el) => gsap.fromTo(el, { rotateX: 22, scale: 0.92, y: 40, opacity: 0.6 }, {
      rotateX: 0, scale: 1, y: 0, opacity: 1, ease: "none",
      scrollTrigger: { trigger: el, start: "top 95%", end: "top 25%", scrub: 0.6 },
    }));

    q("[data-words]").forEach((el) => gsap.from(el.querySelectorAll(".word"), {
      yPercent: 100, opacity: 0, duration: 0.8, ease: "power3.out", stagger: 0.04,
      scrollTrigger: { trigger: el, start: "top 85%" },
    }));

    q("[data-scrub-words]").forEach((el) => gsap.fromTo(el.querySelectorAll(".word"), { opacity: 0.18 }, {
      opacity: 1, ease: "none", stagger: 0.1,
      scrollTrigger: { trigger: el, start: "top 80%", end: "top 35%", scrub: true },
    }));

    q("[data-rise]").forEach((el) => gsap.from(el, {
      y: 40, opacity: 0, duration: 0.9, ease: "power3.out", scrollTrigger: { trigger: el, start: "top 88%" },
    }));

    q("[data-stagger]").forEach((el) => gsap.from(el.children, {
      y: 36, opacity: 0, duration: 0.8, ease: "power3.out", stagger: 0.09, scrollTrigger: { trigger: el, start: "top 85%" },
    }));

    q("[data-marquee]").forEach((el) => gsap.to(el, { xPercent: -50, duration: 40, ease: "none", repeat: -1 }));

    q("[data-line]").forEach((el) => gsap.fromTo(el, { scaleX: 0 }, {
      scaleX: 1, ease: "none", transformOrigin: "0 50%", scrollTrigger: { trigger: el, start: "top 80%", end: "top 30%", scrub: true },
    }));

    q("[data-pin]").forEach((section) => {
      const lines = section.querySelectorAll("[data-pin-line]");
      const tl = gsap.timeline({ scrollTrigger: { trigger: section, start: "top top", end: `+=${lines.length * 110}%`, scrub: 0.5, pin: true } });
      lines.forEach((line, i) => {
        tl.fromTo(line, { opacity: 0, y: 60, filter: "blur(8px)" }, { opacity: 1, y: 0, filter: "blur(0px)", duration: 1 });
        if (i < lines.length - 1) tl.to(line, { opacity: 0, y: -60, filter: "blur(8px)", duration: 1 }, "+=0.6");
      });
      tl.to({}, { duration: 1 });
    });

    q("[data-bars]").forEach((el) => gsap.from(el.children, {
      scaleY: 0, transformOrigin: "50% 100%", duration: 0.6, ease: "power2.out", stagger: 0.025, scrollTrigger: { trigger: el, start: "top 90%" },
    }));
  }
}

/** Counts a number up when it scrolls into view (or sets it at once with reduced motion). */
export function countUp(el: HTMLElement, value: number, format: (n: number) => string): () => void {
  const calm = matchMedia("(prefers-reduced-motion: reduce)").matches && new URLSearchParams(location.search).get("motion") !== "full";
  if (calm) { el.textContent = format(value); return () => undefined; }
  const state = { n: 0 };
  const tween = gsap.to(state, {
    n: value, duration: 1.6, ease: "power2.out", onUpdate: () => { el.textContent = format(state.n); },
    scrollTrigger: { trigger: el, start: "top 92%" },
  });
  return () => { tween.scrollTrigger?.kill(); tween.kill(); };
}

/** Cards follow the pointer with a soft light (CSS reads --mx / --my). */
export function pointerGlow(root: HTMLElement): () => void {
  const move = (e: PointerEvent) => {
    const card = (e.target as HTMLElement).closest<HTMLElement>(".lcard-glow");
    if (!card) return;
    const r = card.getBoundingClientRect();
    card.style.setProperty("--mx", `${e.clientX - r.left}px`);
    card.style.setProperty("--my", `${e.clientY - r.top}px`);
  };
  root.addEventListener("pointermove", move);
  return () => root.removeEventListener("pointermove", move);
}
