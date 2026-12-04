import { useEffect, useState, type ReactNode } from "react";
import { useNavigate } from "@tanstack/react-router";
import { publicLocate } from "./publicApi";

const ITEM_PATH = /^\/projects\/p\/([^/]+)\/i\/([^/?#]+)/;

export function PublicItemGate({ fallback }: { fallback: ReactNode }) {
  const navigate = useNavigate();
  const match = ITEM_PATH.exec(location.pathname);
  const [checked, setChecked] = useState(!match);
  useEffect(() => {
    if (!match) return;
    let live = true;
    void publicLocate(match[1], match[2]).then(at => {
      if (!live) return;
      if (at) void navigate({ to: "/public/$slug/i/$number", params: { slug: at.slug, number: String(at.number) }, replace: true });
      else setChecked(true);
    });
    return () => { live = false; };
  }, [match?.[1], match?.[2]]);
  return checked ? <>{fallback}</> : null;
}
