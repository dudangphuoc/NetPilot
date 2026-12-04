import { useState } from "react";
import { Card, t } from "@copilot/ui";

const prefix = "copilot.tasks.";

function layoutKeys(): string[] {
  try {
    return Array.from({ length: localStorage.length }, (_, i) => localStorage.key(i) ?? "").filter((k) => k.startsWith(prefix));
  } catch {
    return [];
  }
}

export function MeLayout() {
  const [count, setCount] = useState(layoutKeys().length);
  const reset = () => {
    for (const k of layoutKeys()) {
      try { localStorage.removeItem(k); } catch { }
    }
    setCount(0);
    location.reload();
  };
  return (
    <Card title={t("Bố cục")} actions={<button className="btn-ghost" disabled={count === 0} onClick={reset}>{t("Đặt lại bố cục")}</button>}>
      <div className="text-sm tabular-nums text-fg-muted">{t("{n} tuỳ chỉnh đã lưu trên trình duyệt này", { n: count })}</div>
    </Card>
  );
}
