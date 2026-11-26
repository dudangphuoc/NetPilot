import { cx } from "./index";

const palette = ["bg-sky-600", "bg-violet-600", "bg-emerald-600", "bg-amber-600", "bg-rose-600", "bg-indigo-600", "bg-teal-600"];

/** A user's avatar: their uploaded picture, else initials on a colour picked from their id. */
export function Avatar({ name, id, url, size = 32 }: { name: string; id: string; url?: string; size?: number }) {
  const initials = name.split(/\s+/).filter(Boolean).slice(-2).map((p) => p[0]!.toUpperCase()).join("") || "?";
  const colour = palette[[...id].reduce((n, c) => n + c.charCodeAt(0), 0) % palette.length];
  const style = { width: size, height: size, fontSize: Math.round(size * 0.4) };
  return url
    ? <img src={url} alt={name} className="shrink-0 rounded-full object-cover" style={style} />
    : <span className={cx("inline-flex shrink-0 select-none items-center justify-center rounded-full font-semibold text-white", colour)} style={style} aria-hidden>{initials}</span>;
}
