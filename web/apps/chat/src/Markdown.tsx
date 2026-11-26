import { t } from "@copilot/ui";
import { useState, type ReactNode } from "react";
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
export function Markdown({ text }: { text: string }) {
  return (
    <div className="prose-chat">
      <ReactMarkdown remarkPlugins={[remarkGfm]} skipHtml
        components={{
          a: ({ href, children }) => <a href={fileHref(href)} target="_blank" rel="noopener noreferrer" className="text-primary underline">{children}</a>,
          img: ({ src, alt }) => <img src={fileHref(typeof src === "string" ? src : undefined)} alt={alt ?? ""} className="my-2 max-h-96 rounded-lg border border-line" loading="lazy" />,
          pre: ({ children }) => <CodeBlock>{children}</CodeBlock>,
          table: ({ children }) => <div className="my-2 overflow-x-auto"><table className="text-sm">{children}</table></div>,
        }}>
        {text}
      </ReactMarkdown>
    </div>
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
