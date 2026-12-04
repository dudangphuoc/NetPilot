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

export function runPixelCheck(root: ParentNode = document): Rule[] {
  const rules: Rule[] = [];
  const add = (name: string, values: number[], ok: (v: number[]) => boolean) => rules.push({ name, pass: values.length > 0 && ok(values), detail: fmt(values) });
  const left = cards(root.querySelector("[data-pc=left]"));
  const right = cards(root.querySelector("[data-pc=right]"));
  const all = [...left, ...right];
  add("first cards share top", [left[0], right[0]].filter(Boolean).map((c) => c.getBoundingClientRect().top), (v) => v.length === 2 && same(v));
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
  const header = root.querySelector("[data-pc=header]");
  const items = header ? [...header.querySelectorAll("[data-pc=hitem]")] : [];
  add("header items are 32px high", items.map((i) => i.getBoundingClientRect().height), (v) => v.every((h) => near(h, 32)));
  add("header items share top", items.map((i) => i.getBoundingClientRect().top), same);
  for (const r of rules) console.log(`[pixelcheck] ${r.pass ? "PASS" : "FAIL"} ${r.name} (${r.detail})`);
  console.log(`[pixelcheck] ${rules.every((r) => r.pass) ? "PASS" : "FAIL"} ${rules.filter((r) => r.pass).length}/${rules.length}`);
  return rules;
}
