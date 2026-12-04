import type { ReactNode } from "react";
import { PageHeader, t } from "@copilot/ui";
import { meLabels, meSections, type MeSection } from "../features";
import { MeAppearance } from "./MeAppearance";
import { MeLayout } from "./MeLayout";
import { MeGitHub } from "./MeGitHub";
import { MeInvites } from "./MeInvites";
import { MeTasks } from "./MeTasks";
import { MeActivity } from "./MeActivity";
import { MeTime } from "./MeTime";

const bodies: Record<MeSection, () => ReactNode> = {
  tasks: () => <MeTasks />,
  activity: () => <MeActivity />,
  time: () => <MeTime />,
  appearance: () => <MeAppearance />,
  layout: () => <MeLayout />,
  github: () => <MeGitHub />,
  invites: () => <MeInvites />,
};

export function MePage({ section }: { section: string }) {
  const current = (meSections as readonly string[]).includes(section) ? section as MeSection : "tasks";
  return (
    <div className="page">
      <div className="page-body">
        <PageHeader title={t(meLabels[current])} />
        {bodies[current]()}
      </div>
    </div>
  );
}
