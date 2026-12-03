import ReactMarkdown from "react-markdown";
import remarkGfm from "remark-gfm";

const FILE_ID = /^(?:\/?files\/|file:)?([0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12})$/i;

function internalFile(href: string | undefined): string | undefined {
  const m = href ? FILE_ID.exec(href.trim()) : null;
  return m ? `/files/${m[1].toLowerCase()}` : undefined;
}

function fileHref(href: string | undefined): string | undefined {
  return internalFile(href) ?? href;
}

function SafeImage({ src, alt }: { src?: unknown; alt?: string }) {
  const raw = typeof src === "string" ? src : undefined;
  const local = internalFile(raw);
  if (local) return <img src={local} alt={alt ?? ""} className="my-2 max-h-72 rounded-lg border border-line" loading="lazy" />;
  if (!raw) return <>{alt ?? ""}</>;
  return <a href={raw} target="_blank" rel="noopener noreferrer" className="text-primary underline">{alt || raw}</a>;
}

export function Markdown({ text }: { text: string }) {
  return (
    <div className="prose-chat text-sm">
      <ReactMarkdown remarkPlugins={[remarkGfm]} skipHtml
        components={{
          a: ({ href, children }) => <a href={fileHref(href)} target="_blank" rel="noopener noreferrer" className="text-primary underline">{children}</a>,
          img: ({ src, alt }) => <SafeImage src={src} alt={alt} />,
          pre: ({ children }) => <pre className="my-2 overflow-x-auto rounded-lg bg-surface-2 p-3 text-xs mono">{children}</pre>,
          table: ({ children }) => <div className="my-2 overflow-x-auto"><table className="text-xs">{children}</table></div>,
        }}>
        {text}
      </ReactMarkdown>
    </div>
  );
}
