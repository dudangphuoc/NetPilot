import { gsap } from "gsap";
import { ScrollTrigger } from "gsap/ScrollTrigger";

gsap.registerPlugin(ScrollTrigger);

/** Page motion (GSAP + ScrollTrigger), driven by data attributes so the markup stays plain React:
 * data-intro (hero words rise on load) · data-intro-fade (hero lines after it) · data-words (words rise in on scroll)
 * · data-rise (fade up on enter) · data-stagger (children one by one) · data-marquee (endless row)
 * · data-line (progress line drawn with scroll) · data-bars (bars grow).
 *
 * C-47: motion runs in every browser. It used to switch off entirely when the OS asked for reduced motion (Windows
 * "Animation effects" off, macOS "Reduce motion", most VMs and remote desktops), which read as "this browser has no
 * animation". Reduced motion now keeps the same effects with shorter travel; nothing on the page pins, tilts or blurs.
 * ?motion=calm previews the reduced version. */
export function animate(root: HTMLElement): () => void {
  const ctx = gsap.context(() => run(root, reduced()), root);
  // Fonts and the live status panel change heights after the first layout; re-measure once things settle.
  const refresh = () => ScrollTrigger.refresh();
  window.addEventListener("load", refresh);
  document.fonts?.ready.then(refresh).catch(() => undefined);
  return () => { window.removeEventListener("load", refresh); ctx.revert(); };
}

export function reduced(): boolean {
  const q = new URLSearchParams(location.search).get("motion");
  if (q === "calm") return true;
  if (q === "full") return false;
  return matchMedia("(prefers-reduced-motion: reduce)").matches;
}

function run(root: HTMLElement, calm: boolean) {
  const q = (sel: string) => gsap.utils.toArray<HTMLElement>(root.querySelectorAll(sel));
  const rise = calm ? 10 : 28;

  gsap.timeline({ defaults: { ease: "power3.out" } })
    .from(q("[data-intro] .word"), { yPercent: calm ? 30 : 105, opacity: 0, duration: calm ? 0.6 : 0.9, stagger: 0.045 })
    .from(q("[data-intro-fade]"), { y: rise / 2, opacity: 0, duration: 0.7, stagger: 0.08 }, "-=0.5");

  q("[data-words]").forEach((el) => gsap.from(el.querySelectorAll(".word"), {
    yPercent: calm ? 30 : 100, opacity: 0, duration: 0.8, ease: "power3.out", stagger: 0.04,
    scrollTrigger: { trigger: el, start: "top 88%", once: true },
  }));

  q("[data-rise]").forEach((el) => gsap.from(el, {
    y: rise, opacity: 0, duration: 0.8, ease: "power3.out", scrollTrigger: { trigger: el, start: "top 90%", once: true },
  }));

  q("[data-stagger]").forEach((el) => gsap.from(el.children, {
    y: rise, opacity: 0, duration: 0.7, ease: "power3.out", stagger: 0.08, scrollTrigger: { trigger: el, start: "top 88%", once: true },
  }));

  q("[data-marquee]").forEach((el) => gsap.to(el, { xPercent: -50, duration: calm ? 80 : 45, ease: "none", repeat: -1 }));

  q("[data-line]").forEach((el) => gsap.fromTo(el, { scaleX: 0 }, {
    scaleX: 1, ease: "none", transformOrigin: "0 50%", scrollTrigger: { trigger: el, start: "top 85%", end: "top 40%", scrub: true },
  }));

  q("[data-bars]").forEach((el) => gsap.from(el.children, {
    scaleY: 0, transformOrigin: "50% 100%", duration: 0.6, ease: "power2.out", stagger: 0.025,
    scrollTrigger: { trigger: el, start: "top 92%", once: true },
  }));
}

/** Counts a number up when it scrolls into view. */
export function countUp(el: HTMLElement, value: number, format: (n: number) => string): () => void {
  const state = { n: 0 };
  el.textContent = format(0);
  const tween = gsap.to(state, {
    n: value, duration: reduced() ? 0.8 : 1.6, ease: "power2.out", onUpdate: () => { el.textContent = format(state.n); },
    scrollTrigger: { trigger: el, start: "top 95%", once: true },
  });
  return () => { tween.scrollTrigger?.kill(); tween.kill(); el.textContent = format(value); };
}
