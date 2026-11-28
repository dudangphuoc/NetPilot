import { Fragment, useSyncExternalStore, type ReactNode } from "react";
import { en } from "./locales/en";

/** UI languages. Vietnamese is the source language: t("…") takes the Vietnamese text and looks up the translation. */
// The UI starts in English (C-47) until a language is chosen.
export type Lang = "vi" | "en";
const KEY = "copilot.lang";
const listeners = new Set<() => void>();
const dictionaries: Record<Lang, Record<string, string> | null> = { vi: null, en };

function initial(): Lang {
  try { const saved = localStorage.getItem(KEY); if (saved === "vi" || saved === "en") return saved; } catch { /* storage blocked */ }
  return "en"; // C-47: English unless the person picked Vietnamese (saved choice, or the profile language once signed in)
}

let current: Lang = initial();
if (typeof document !== "undefined") document.documentElement.lang = current;

export const languages: { code: Lang; label: string }[] = [{ code: "vi", label: "Tiếng Việt" }, { code: "en", label: "English" }];

export function getLanguage(): Lang { return current; }

export function setLanguage(lang: Lang) {
  if (lang === current) return;
  current = lang;
  try { localStorage.setItem(KEY, lang); } catch { /* storage blocked */ }
  if (typeof document !== "undefined") document.documentElement.lang = lang;
  listeners.forEach((l) => l());
}

/** Translate a Vietnamese UI string; {name} placeholders are filled from vars. Missing translations fall back to Vietnamese. */
export function t(text: string, vars?: Record<string, string | number>): string {
  const out = dictionaries[current]?.[text] ?? text;
  return vars ? out.replace(/\{(\w+)\}/g, (m, k) => (k in vars ? String(vars[k]) : m)) : out;
}

export function locale(): string { return current === "vi" ? "vi-VN" : "en-US"; }

/** Re-renders the whole app when the language changes. */
export function I18nRoot({ children }: { children: ReactNode }) {
  const lang = useSyncExternalStore((cb) => { listeners.add(cb); return () => listeners.delete(cb); }, getLanguage, getLanguage);
  return <Fragment key={lang}>{children}</Fragment>;
}

export function useLanguage(): Lang {
  return useSyncExternalStore((cb) => { listeners.add(cb); return () => listeners.delete(cb); }, getLanguage, getLanguage);
}
