import { cx } from "@copilot/ui";
import { projectColour } from "./projectPrefs";

export function ProjectAvatar({ id, name, projectKey, size = 32 }: { id: string; name: string; projectKey: string; size?: number }) {
  const letter = (projectKey || name).trim().slice(0, 2).toUpperCase() || "?";
  const style = { width: size, height: size, fontSize: Math.round(size * 0.38) };
  return (
    <span className={cx("inline-flex shrink-0 select-none items-center justify-center rounded-lg font-semibold text-white", projectColour(id))} style={style} aria-hidden>
      {letter}
    </span>
  );
}
