import { t } from "@copilot/ui";
import { useState, type ReactNode } from "react";
import { linkCites, type Cite } from "./citations";
import ReactMarkdown from "react-markdown";
import remarkGfm from "remark-gfm";

const FILE_ID = /^(?:\/?files\/|file:)?([0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12})$/i;

/** Links the model writes to a generated file ("<id>", "files/<id>", "file:<id>") point at the download route
 * /files/<id>; without this a bare id resolves relative to the conversation URL and the download fails. */
export function fileHref(href: string | undefined): string | undefined {
  const m = href ? FILE_ID.exec(href.trim()) : null;
  return m ? `/files/${m[1].toLowerCase()}` : href;
}

/** Assistant text: GitHub-flavoured Markdown, raw HTML is never rendered (react-markdown default), links open in a new
 * tab with noopener, file links are normalised, code blocks get a copy button. */
export function Markdown({ text, cites }: { text: string; cites?: Map<number, Cite> }) {
  return (
    <div className="prose-chat">
      <ReactMarkdown remarkPlugins={[remarkGfm]} skipHtml
        components={{
          a: ({ href, children }) => href?.startsWith("#cite-") && cites?.get(Number(href.slice(6)))
            ? <CiteChip cite={cites.get(Number(href.slice(6)))!} />
            : <a href={fileHref(href)} target="_blank" rel="noopener noreferrer" className="text-primary underline">{children}</a>,
          img: ({ src, alt }) => <img src={fileHref(typeof src === "string" ? src : undefined)} alt={alt ?? ""} className="my-2 max-h-96 rounded-lg border border-line" loading="lazy" />,
          pre: ({ children }) => <CodeBlock>{children}</CodeBlock>,
          table: ({ children }) => <div className="my-2 overflow-x-auto"><table className="text-sm">{children}</table></div>,
        }}>
        {cites ? linkCites(text, cites) : text}
      </ReactMarkdown>
    </div>
  );
}

/** [n] as a chip; hover or focus shows the source and the passage. */
function CiteChip({ cite }: { cite: Cite }) {
  return (
    <span className="group relative inline-block align-baseline">
      <button type="button" className="mx-0.5 rounded-md bg-primary/15 px-1.5 text-[11px] font-semibold text-primary hover:bg-primary/25 focus:outline-none focus-visible:ring-2 focus-visible:ring-primary"
        aria-label={t("Nguồn {n}: {s}", { n: cite.n, s: cite.source })}>{cite.n}</button>
      <span role="tooltip" className="pointer-events-none invisible absolute bottom-full right-0 z-30 mb-1 w-80 max-w-[80vw] rounded-lg border border-line bg-overlay p-2 text-left text-xs opacity-0 shadow-xl transition group-focus-within:visible group-focus-within:opacity-100 group-hover:visible group-hover:opacity-100">
        <span className="mb-1 block font-semibold text-fg">[{cite.n}] {cite.source}</span>
        <span className="line-clamp-6 block whitespace-pre-wrap text-fg-muted">{cite.text}</span>
      </span>
    </span>
  );
}

function CodeBlock({ children }: { children: ReactNode }) {
  const [copied, setCopied] = useState(false);
  const copy = (e: React.MouseEvent<HTMLButtonElement>) => {
    const code = e.currentTarget.parentElement?.querySelector("code")?.textContent ?? "";
    void navigator.clipboard.writeText(code).then(() => { setCopied(true); setTimeout(() => setCopied(false), 1200); });
  };
  return (
    <div className="relative my-2">
      <button onClick={copy} className="absolute right-2 top-2 rounded bg-surface px-2 py-0.5 text-xs text-fg-muted hover:text-fg">{copied ? t("Đã chép") : t("Chép")}</button>
      <pre className="overflow-x-auto rounded-lg bg-surface-2 p-3 text-xs mono">{children}</pre>
    </div>
  );
}
