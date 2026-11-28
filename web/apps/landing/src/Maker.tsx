import { useEffect } from "react";
import { useQuery } from "@tanstack/react-query";
import { ScrollTrigger } from "gsap/ScrollTrigger";
import ReactMarkdown from "react-markdown";
import remarkGfm from "remark-gfm";
import { ArrowUpRight, Github, Globe, Mail } from "lucide-react";
import { api } from "@copilot/client";
import { t } from "@copilot/ui";

/** "Who makes Copilot" (C-48): the main workspace's profile when it is marked for the landing page; nothing otherwise. */
export function Maker() {
  const q = useQuery({ queryKey: ["landing-profile"], queryFn: () => api.identity.getLandingProfile({}), staleTime: 5 * 60_000 });
  const p = q.data?.profile;
  // Loaded after the page's scroll triggers were measured: re-measure once this section takes its height.
  useEffect(() => { if (p) requestAnimationFrame(() => ScrollTrigger.refresh()); }, [p]);
  if (!p || !(p.creatorName || p.about)) return null;
  const links = [
    p.websiteUrl && { href: p.websiteUrl, label: host(p.websiteUrl), icon: <Globe size={14} /> },
    p.repoUrl && { href: p.repoUrl, label: host(p.repoUrl), icon: <Github size={14} /> },
    p.contactEmail && { href: `mailto:${p.contactEmail}`, label: p.contactEmail, icon: <Mail size={14} /> },
  ].filter(Boolean) as { href: string; label: string; icon: React.ReactNode }[];
  return (
    <section id="maker" className="site scroll-mt-24 py-24">
      <div className="grid gap-10 lg:grid-cols-[minmax(0,5fr)_minmax(0,7fr)]">
        <div>
          <div className="eyebrow">{t("Người làm ra Copilot")}</div>
          <h2 className="heading mt-4 text-balance">{p.creatorName || p.assistantName || "Copilot"}</h2>
          {p.creatorTitle && <p className="mt-3 text-fg-muted">{p.creatorTitle}</p>}
          {links.length > 0 && (
            <div className="mt-6 flex flex-wrap gap-2">
              {links.map((l) => (
                <a key={l.href} href={l.href} target={l.href.startsWith("mailto:") ? undefined : "_blank"} rel="noopener noreferrer" className="btn-l btn-l-sm btn-line">
                  {l.icon} {l.label} {!l.href.startsWith("mailto:") && <ArrowUpRight size={13} className="text-fg-subtle" />}
                </a>
              ))}
            </div>
          )}
        </div>
        <div className="space-y-6">
          {p.about && <div className="guide [&>p:first-child]:mt-0"><ReactMarkdown remarkPlugins={[remarkGfm]}>{p.about}</ReactMarkdown></div>}
          {p.sections.length > 0 && (
            <div className="grid gap-3 sm:grid-cols-2">
              {p.sections.map((s) => (
                <div key={s.title} className="lcard p-5">
                  <h3 className="text-[15px] font-medium">{s.title}</h3>
                  <div className="guide mt-2 text-sm [&_p]:my-1"><ReactMarkdown remarkPlugins={[remarkGfm]}>{s.body}</ReactMarkdown></div>
                </div>
              ))}
            </div>
          )}
        </div>
      </div>
    </section>
  );
}

function host(url: string) {
  try { const u = new URL(url); return (u.host + u.pathname).replace(/\/$/, ""); } catch { return url; }
}
