import type { SprintData, SprintItem } from "./sprintTypes";

const people = ["Member A", "Member B", "Member C", "Member D"];
const topics = ["Login form", "Payment retry", "Search filter", "Export button", "Profile page", "Email digest", "Audit log", "Rate limit",
  "Dark mode", "Onboarding tour", "Webhook retry", "Cache warmup"];
const kinds = ["feature", "bug", "story", "task"];
const shapes: [string, string, string, boolean, string, string[]][] = [
  ["Done", "done", "", true, "", []],
  ["Done", "done", "", true, "", []],
  ["Done", "done", "no_release", false, "Waiting for the next deploy window", []],
  ["Done", "done", "release_draft", false, "", []],
  ["In review", "in_progress", "in_review", false, "", []],
  ["In progress", "in_progress", "blocked", false, "Depends on a vendor API key", ["blocked"]],
  ["QA failed", "in_progress", "failed_qa", false, "", ["failed-qa"]],
  ["In progress", "in_progress", "in_progress", false, "", []],
  ["Todo", "todo", "not_started", false, "", []],
  ["Done", "done", "", true, "", []],
  ["Todo", "todo", "not_started", false, "", []],
  ["In progress", "in_progress", "in_progress", false, "", []],
];

function day(base: Date, offset: number): string {
  const d = new Date(base.getTime() + offset * 86400000);
  return d.toISOString().slice(0, 10);
}

function item(i: number, start: Date): SprintItem {
  const [status, category, reason, released, note, extra] = shapes[i % shapes.length];
  const progress = released || category === "done" ? 100 : status === "In review" ? 75 : category === "in_progress" ? 50 : 0;
  return {
    id: `sample-${i}`, key: `DEMO-${101 + i}`, title: topics[i % topics.length], status, statusCategory: category,
    assignee: i % 5 === 4 ? "" : people[i % people.length], labels: [kinds[i % kinds.length], ...extra],
    points: i % 6 === 5 ? null : [1, 2, 3, 5, 8][i % 5], hours: [2, 4, 6, 8, 12][i % 5], progress, released, reason,
    releaseNote: note, releaseVersion: released ? (i < 5 ? "1.8.0" : "1.8.1") : reason === "release_draft" ? "1.9.0" : "",
    releaseTitle: released ? (i < 5 ? "Spring fixes" : "Hotfix") : "", releaseAt: released ? `${day(start, i < 5 ? 6 : 11)}T09:00:00Z` : "",
  };
}

export function sampleData(now = new Date()): SprintData {
  const start = new Date(Date.UTC(now.getUTCFullYear(), now.getUTCMonth(), now.getUTCDate() - 10));
  const sprint = { id: "sample", name: "Sprint 12", startsOn: day(start, 0), endsOn: day(start, 13), state: "active", goal: "Ship the checkout revamp" };
  const items = topics.map((_, i) => item(i, start));
  const keys = (r: string) => items.filter((x) => x.reason === r).map((x) => x.key);
  return {
    sprint, sprints: [sprint], items, nextSprint: "Sprint 13", generatedAt: now.toISOString(),
    risks: [{ code: "blocked", itemKeys: keys("blocked") }, { code: "failed_qa", itemKeys: keys("failed_qa") },
      { code: "unassigned", itemKeys: items.filter((x) => !x.assignee && x.statusCategory !== "done").map((x) => x.key) }].filter((r) => r.itemKeys.length > 0),
  };
}
