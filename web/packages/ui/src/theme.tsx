import { useSyncExternalStore } from "react";
import { Moon, Sun } from "lucide-react";
import { t } from "./i18n";

/** Light / dark for every app (landing, Chat, Admin Dashboard): one key in localStorage, read by an inline script in
 * each index.html before the first paint so the page never flashes the other theme. Dark is the default. */
export type Theme = "light" | "dark";
const KEY = "copilot.theme";
const listeners = new Set<() => void>();

export function getTheme(): Theme {
  return typeof document !== "undefined" && document.documentElement.dataset.theme === "light" ? "light" : "dark";
}

/** Switches the theme; where the browser has View Transitions the two themes cross-fade instead of snapping. */
export function setTheme(next: Theme) {
  const apply = () => {
    document.documentElement.dataset.theme = next;
    try { localStorage.setItem(KEY, next); } catch { /* storage blocked */ }
    listeners.forEach((l) => l());
  };
  const calm = matchMedia("(prefers-reduced-motion: reduce)").matches;
  const doc = document as Document & { startViewTransition?: (cb: () => void) => unknown };
  if (doc.startViewTransition && !calm) doc.startViewTransition(apply); else apply();
}

export function useTheme(): Theme {
  return useSyncExternalStore((cb) => { listeners.add(cb); return () => listeners.delete(cb); }, getTheme, getTheme);
}

export function ThemeToggle({ className }: { className?: string }) {
  const theme = useTheme();
  return (
    <button type="button" onClick={() => setTheme(theme === "dark" ? "light" : "dark")} aria-label={t("Sáng / tối")} title={t("Sáng / tối")}
      className={`grid size-8 place-items-center rounded-md text-fg-muted transition-colors hover:bg-surface-2 hover:text-fg ${className ?? ""}`}>
      {theme === "dark" ? <Sun size={15} /> : <Moon size={15} />}
    </button>
  );
}
