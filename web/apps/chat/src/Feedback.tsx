import { useState } from "react";
import { ThumbsDown, ThumbsUp } from "lucide-react";
import { api, errorMessage } from "@copilot/client";
import { cx, t } from "@copilot/ui";

/** 👍 / 👎 on an answer; 👎 asks for a reason (it may become an eval case in Admin Dashboard). The vote can be changed. */
export function Feedback({ messageId }: { messageId: string }) {
  const [vote, setVote] = useState(0);
  const [asking, setAsking] = useState(false);
  const [reason, setReason] = useState("");
  const [error, setError] = useState<string | null>(null);
  const send = async (rating: number, why = "") => {
    setError(null);
    try { await api.threads.rateMessage({ messageId, rating, reason: why }); setVote(rating); setAsking(false); }
    catch (e) { setError(errorMessage(e)); }
  };
  return (
    <span className="relative inline-flex items-center gap-2">
      <button className={cx("hover:text-fg", vote === 1 ? "text-success" : "text-fg-subtle")} onClick={() => void send(1)} aria-label={t("Câu trả lời tốt")} aria-pressed={vote === 1}><ThumbsUp size={14} /></button>
      <button className={cx("hover:text-fg", vote === -1 ? "text-danger" : "text-fg-subtle")} onClick={() => setAsking((a) => !a)} aria-label={t("Câu trả lời chưa tốt")} aria-pressed={vote === -1}><ThumbsDown size={14} /></button>
      {asking && (
        <span className="absolute left-0 top-6 z-20 w-72 rounded-lg border border-line bg-surface p-2 shadow-lg">
          <textarea className="input mb-2 h-20 w-full text-sm" placeholder={t("Chưa tốt ở đâu? (tuỳ chọn)")} value={reason} onChange={(e) => setReason(e.target.value)} autoFocus />
          <span className="flex justify-end gap-2">
            <button className="btn-ghost px-2 py-0.5 text-xs" onClick={() => setAsking(false)}>{t("Huỷ")}</button>
            <button className="btn-primary px-2 py-0.5 text-xs" onClick={() => void send(-1, reason.trim())}>{t("Gửi")}</button>
          </span>
        </span>
      )}
      {error && <span className="text-xs text-danger">{error}</span>}
    </span>
  );
}
