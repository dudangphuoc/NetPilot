/** Copilot mark (C-47): a squared "C" — an open bracket, the work in progress — with a node in its opening: the
 * co-pilot standing where work leaves the loop, i.e. where a person approves. The bracket takes the text colour, the
 * node the brand violet, so the mark reads in both themes. Same geometry in public/favicon.svg. */
export function LogoMark({ size = 22, className }: { size?: number; className?: string }) {
  return (
    <svg width={size} height={size} viewBox="0 0 24 24" fill="none" className={className} aria-hidden="true">
      <path d="M16 4.5H8.5a4 4 0 0 0-4 4v7a4 4 0 0 0 4 4H16" stroke="currentColor" strokeWidth="2.6" strokeLinecap="round" />
      <circle cx="17.5" cy="12" r="2.6" fill="var(--logo-node, #8b5cf6)" />
    </svg>
  );
}

/** Mark + wordmark, for headers. */
export function Logo({ size = 22, className }: { size?: number; className?: string }) {
  return (
    <span className={`inline-flex items-center gap-2 ${className ?? ""}`}>
      <LogoMark size={size} />
      <span className="text-[15px] font-semibold tracking-[-0.02em]">Copilot</span>
    </span>
  );
}
