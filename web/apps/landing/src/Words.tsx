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
