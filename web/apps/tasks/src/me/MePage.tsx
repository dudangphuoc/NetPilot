import type { ReactNode } from "react";
import { PageHeader, t } from "@copilot/ui";
import { meLabels, meSections, type MeSection } from "../features";
import { MeAppearance } from "./MeAppearance";
import { MeLayout } from "./MeLayout";
import { MeGitHub } from "./MeGitHub";
import { MeInvites } from "./MeInvites";

const bodies: Record<MeSection, () => ReactNode> = {
  appearance: () => <MeAppearance />,
  layout: () => <MeLayout />,
  github: () => <MeGitHub />,
  invites: () => <MeInvites />,
};

export function MePage({ section }: { section: string }) {
  const current = (meSections as readonly string[]).includes(section) ? section as MeSection : "appearance";
  return (
    <div className="min-h-0 flex-1 overflow-y-auto p-4">
      <div className="flex flex-col gap-4">
        <PageHeader title={t(meLabels[current])} />
        {bodies[current]()}
      </div>
    </div>
  );
}
