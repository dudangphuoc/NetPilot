import { useSyncExternalStore } from "react";

const favoritesKey = "copilot.projects.favorites";
const recentKey = "copilot.projects.recent";
const recentMax = 5;
const listeners = new Set<() => void>();

function readList(key: string): string[] {
  try {
    const raw = JSON.parse(localStorage.getItem(key) ?? "[]");
    return Array.isArray(raw) ? raw.filter((v): v is string => typeof v === "string") : [];
  } catch { return []; }
}

function writeList(key: string, value: string[]) {
  try { localStorage.setItem(key, JSON.stringify(value)); } catch { return; }
  cache.delete(key);
  listeners.forEach((l) => l());
}

const cache = new Map<string, string[]>();

function snapshot(key: string): string[] {
  let value = cache.get(key);
  if (!value) { value = readList(key); cache.set(key, value); }
  return value;
}

function subscribe(listener: () => void) {
  listeners.add(listener);
  return () => { listeners.delete(listener); };
}

export function useFavorites(): string[] {
  return useSyncExternalStore(subscribe, () => snapshot(favoritesKey));
}

export function useRecentProjects(): string[] {
  return useSyncExternalStore(subscribe, () => snapshot(recentKey));
}

export function toggleFavorite(id: string) {
  const list = snapshot(favoritesKey);
  writeList(favoritesKey, list.includes(id) ? list.filter((v) => v !== id) : [id, ...list]);
}

export function pushRecentProject(id: string) {
  const list = snapshot(recentKey);
  if (list[0] === id) return;
  writeList(recentKey, [id, ...list.filter((v) => v !== id)].slice(0, recentMax));
}

const palette = ["bg-sky-600", "bg-violet-600", "bg-emerald-600", "bg-amber-600", "bg-rose-600", "bg-indigo-600", "bg-teal-600", "bg-fuchsia-600"];

export function projectColour(id: string): string {
  return palette[[...id].reduce((n, c) => (n * 31 + c.charCodeAt(0)) % 9973, 7) % palette.length]!;
}
