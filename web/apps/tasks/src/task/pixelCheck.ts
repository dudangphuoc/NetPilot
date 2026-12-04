type Rule = { name: string; pass: boolean; detail: string };

const near = (a: number, b: number) => Math.abs(a - b) < 0.5;

function same(values: number[]): boolean {
  return values.every((v) => near(v, values[0]));
}

function fmt(values: number[]): string {
  return values.map((v) => Math.round(v * 100) / 100).join(", ");
}

function cards(column: Element | null): HTMLElement[] {
  return column ? [...column.children].filter((c): c is HTMLElement => c instanceof HTMLElement && c.classList.contains("card")) : [];
}

function visible(el: Element): boolean {
  return !el.closest("[data-pc=skip]") && el.getBoundingClientRect().height > 0;
}

function textLeft(cell: Element): number | null {
  const control = cell.querySelector("select, input:not([type=checkbox]):not([type=radio])");
  if (control && visible(control)) {
    const s = getComputedStyle(control);
    return control.getBoundingClientRect().left + parseFloat(s.borderLeftWidth) + parseFloat(s.paddingLeft);
  }
  const walker = document.createTreeWalker(cell, NodeFilter.SHOW_TEXT, { acceptNode: (n) => (n.textContent?.trim() && !n.parentElement?.closest("button, [data-pc=skip], .badge") ? NodeFilter.FILTER_ACCEPT : NodeFilter.FILTER_REJECT) });
  const node = walker.nextNode();
  if (!node) return null;
  const range = document.createRange();
  range.selectNodeContents(node);
  return range.getBoundingClientRect().left;
}

export function runPixelCheck(root: ParentNode = document): Rule[] {
  const rules: Rule[] = [];
  const add = (name: string, values: number[], ok: (v: number[]) => boolean) => rules.push({ name, pass: values.length > 0 && ok(values), detail: fmt(values) });
  const left = cards(root.querySelector("[data-pc=left]"));
  const right = cards(root.querySelector("[data-pc=right]"));
  const all = [...left, ...right];
  if (right.length > 0) add("first cards share top", [left[0], right[0]].filter(Boolean).map((c) => c.getBoundingClientRect().top), (v) => v.length === 2 && same(v));
  const chips = [...root.querySelectorAll("[data-pc=chip]")];
  add("key chips share height", chips.map((c) => c.getBoundingClientRect().height), same);
  add("left column cards share left edge", left.map((c) => c.getBoundingClientRect().left), same);
  add("right column cards share left edge", right.map((c) => c.getBoundingClientRect().left), same);
  const gaps = (list: HTMLElement[]) => list.slice(1).map((c, i) => c.getBoundingClientRect().top - list[i].getBoundingClientRect().bottom);
  add("gap between cards is 16px", [...gaps(left), ...gaps(right)], (v) => v.every((g) => near(g, 16)));
  add("card padding is 16px", all.flatMap((c) => { const s = getComputedStyle(c); return [s.paddingTop, s.paddingRight, s.paddingBottom, s.paddingLeft].map(parseFloat); }), (v) => v.every((p) => near(p, 16)));
  add("card header height is 36px", all.map((c) => c.firstElementChild).filter((h): h is Element => !!h?.querySelector(":scope > h2")).map((h) => h.getBoundingClientRect().height), (v) => v.every((h) => near(h, 36)));
  const props = [...root.querySelectorAll("[data-pc=props]")];
  add("property label cells are 36px", props.flatMap((p) => [...p.querySelectorAll(":scope > [data-pc=label]")].map((l) => l.getBoundingClientRect().height)), (v) => v.every((h) => near(h, 36)));
  add("property value cells share left edge", props.flatMap((p) => [...p.querySelectorAll(":scope > [data-pc=value]")].map((l) => l.getBoundingClientRect().left)), same);
  const controls = props.flatMap((p) => [...p.querySelectorAll("select, input:not([type=checkbox]):not([type=radio]):not([type=file]), [data-pc=control]")].filter(visible));
  add("property controls are 32px high", controls.map((c) => c.getBoundingClientRect().height), (v) => v.every((h) => near(h, 32)));
  add("property controls share right edge", controls.filter((c) => c.closest("[data-pc=props]") === props[0]).map((c) => c.getBoundingClientRect().right), same);
  add("property value text shares left edge", props.flatMap((p) => [...p.querySelectorAll("[data-pc=value] select, [data-pc=value] input:not([type=checkbox]), [data-pc=text]")].filter(visible).map((c) => c.getBoundingClientRect().left + parseFloat(getComputedStyle(c).borderLeftWidth) + parseFloat(getComputedStyle(c).paddingLeft))), same);
  add("property label cells share width", props.flatMap((p) => [...p.querySelectorAll(":scope > [data-pc=label]")].map((l) => l.getBoundingClientRect().width)), same);
  add("property value text starts at same x", props.flatMap((p) => [...p.querySelectorAll(":scope > [data-pc=value]")].map(textLeft).filter((x): x is number => x !== null)), same);
  add("card content starts at card left + 16", all.flatMap((c) => [...c.children].filter(visible).map((k) => k.getBoundingClientRect().left - c.getBoundingClientRect().left)), (v) => v.every((x) => near(x, 16)));
  const headers = all.map((c) => c.firstElementChild).filter((h): h is HTMLElement => !!h?.querySelector(":scope > h2"));
  add("header to content gap is equal", headers.map((h) => h.nextElementSibling).filter((n): n is Element => !!n && visible(n)).map((n) => n.getBoundingClientRect().top - (n.previousElementSibling as Element).getBoundingClientRect().bottom), same);
  const tabs = [...root.querySelectorAll("[data-pc=tab]")];
  add("tab underline flush with header bottom", tabs.map((tb) => tb.closest(".card > div")!.getBoundingClientRect().bottom - tb.getBoundingClientRect().bottom), (v) => v.every((d) => near(d, 0)));
  add("tabs are 36px high", tabs.map((tb) => tb.getBoundingClientRect().height), (v) => v.every((h) => near(h, 36)));
  const send = root.querySelector("[data-pc=send]");
  const area = send?.closest("form")?.querySelector("textarea");
  rules.push({ name: "send button right edge equals textarea right edge", pass: !send || !area || near(send.getBoundingClientRect().right, area.getBoundingClientRect().right), detail: send && area ? fmt([send.getBoundingClientRect().right, area.getBoundingClientRect().right]) : "no composer" });
  const overflow = all.flatMap((c) => [...c.querySelectorAll<HTMLElement>("*")]).filter((e) => visible(e) && !(e instanceof HTMLTextAreaElement) && !(e instanceof HTMLSelectElement) && !(e instanceof HTMLInputElement) && getComputedStyle(e).overflowX !== "auto" && e.scrollWidth > e.clientWidth + 1 && e.clientWidth > 0);
  rules.push({ name: "no text overflows its box", pass: overflow.length === 0, detail: overflow.slice(0, 5).map((e) => `${e.tagName.toLowerCase()}.${String(e.className).split(" ").slice(0, 3).join(".")}`).join(" | ") || "none" });
  const header = root.querySelector("[data-pc=header]");
  const items = header ? [...header.querySelectorAll("[data-pc=hitem]")] : [];
  add("header items are 32px high", items.map((i) => i.getBoundingClientRect().height), (v) => v.every((h) => near(h, 32)));
  add("header items share top", items.map((i) => i.getBoundingClientRect().top), same);
  for (const r of rules) console.log(`[pixelcheck] ${r.pass ? "PASS" : "FAIL"} ${r.name} (${r.detail})`);
  console.log(`[pixelcheck] ${rules.every((r) => r.pass) ? "PASS" : "FAIL"} ${rules.filter((r) => r.pass).length}/${rules.length}`);
  return rules;
}
