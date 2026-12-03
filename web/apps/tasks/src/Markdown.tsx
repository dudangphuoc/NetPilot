import ReactMarkdown from "react-markdown";
import remarkGfm from "remark-gfm";

const FILE_ID = /^(?:\/?files\/|file:)?([0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12})$/i;

function fileHref(href: string | undefined): string | undefined {
  const m = href ? FILE_ID.exec(href.trim()) : null;
  return m ? `/files/${m[1].toLowerCase()}` : href;
}

export function Markdown({ text }: { text: string }) {
  return (
    <div className="prose-chat text-sm">
      <ReactMarkdown remarkPlugins={[remarkGfm]} skipHtml
        components={{
          a: ({ href, children }) => <a href={fileHref(href)} target="_blank" rel="noopener noreferrer" className="text-primary underline">{children}</a>,
          img: ({ src, alt }) => <img src={fileHref(typeof src === "string" ? src : undefined)} alt={alt ?? ""} className="my-2 max-h-72 rounded-lg border border-line" loading="lazy" />,
          pre: ({ children }) => <pre className="my-2 overflow-x-auto rounded-lg bg-surface-2 p-3 text-xs mono">{children}</pre>,
          table: ({ children }) => <div className="my-2 overflow-x-auto"><table className="text-xs">{children}</table></div>,
        }}>
        {text}
      </ReactMarkdown>
    </div>
  );
}
