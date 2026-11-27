/** Splits a sentence into word spans so GSAP can move each word; the outer span clips the rise. Plain text for
 * screen readers (aria-label on the parent is set by the caller when needed). */
export function Words({ text, className }: { text: string; className?: string }) {
  return (
    <>
      {text.split(" ").map((w, i) => (
        <span key={i} className="inline-block overflow-hidden pb-[0.08em] align-bottom">
          <span className={`word ${className ?? ""}`}>{w}</span>
          {" "}
        </span>
      ))}
    </>
  );
}
