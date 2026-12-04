import { createClient, ConnectError, type Client } from "@connectrpc/connect";
import { createGrpcWebTransport } from "@connectrpc/connect-web";
import { AuthService } from "./gen/copilot/v1/auth_pb";
import { IdentityService } from "./gen/copilot/v1/identity_pb";
import { ProviderService } from "./gen/copilot/v1/providers_pb";
import { AgentService } from "./gen/copilot/v1/agents_pb";
import { ToolService } from "./gen/copilot/v1/tools_pb";
import { RunService } from "./gen/copilot/v1/runs_pb";
import { GovernanceService } from "./gen/copilot/v1/governance_pb";
import { ChatService } from "./gen/copilot/v1/chat_pb";
import { ThreadService } from "./gen/copilot/v1/threads_pb";
import { OpsService } from "./gen/copilot/v1/ops_pb";
import { FilesService } from "./gen/copilot/v1/files_pb";
import { EvalsService } from "./gen/copilot/v1/evals_pb";
import { KnowledgeService } from "./gen/copilot/v1/knowledge_pb";
import { ContextService } from "./gen/copilot/v1/context_pb";
import { TasksService } from "./gen/copilot/v1/tasks_pb";
import { TasksAccessService } from "./gen/copilot/v1/tasks_access_pb";
import { TasksDetailService } from "./gen/copilot/v1/tasks_detail_pb";
import { TasksGitHubService } from "./gen/copilot/v1/tasks_github_pb";
import { TasksHistoryService } from "./gen/copilot/v1/tasks_history_pb";
import { TasksReportsService } from "./gen/copilot/v1/tasks_reports_pb";
import { TasksJiraService } from "./gen/copilot/v1/tasks_jira_pb";
import { TasksQualityService } from "./gen/copilot/v1/tasks_quality_pb";
import { TasksPortfolioService } from "./gen/copilot/v1/tasks_portfolio_pb";

const transport = createGrpcWebTransport({ baseUrl: location.origin, fetch: (input, init) => fetch(input, { ...init, credentials: "same-origin" }) });

export const api = {
  auth: createClient(AuthService, transport),
  identity: createClient(IdentityService, transport),
  providers: createClient(ProviderService, transport),
  agents: createClient(AgentService, transport),
  tools: createClient(ToolService, transport),
  runs: createClient(RunService, transport),
  governance: createClient(GovernanceService, transport),
  chat: createClient(ChatService, transport),
  threads: createClient(ThreadService, transport),
  ops: createClient(OpsService, transport),
  files: createClient(FilesService, transport),
  evals: createClient(EvalsService, transport),
  knowledge: createClient(KnowledgeService, transport),
  context: createClient(ContextService, transport),
  tasks: createClient(TasksService, transport),
  tasksAccess: createClient(TasksAccessService, transport),
  tasksDetail: createClient(TasksDetailService, transport),
  tasksGitHub: createClient(TasksGitHubService, transport),
  tasksHistory: createClient(TasksHistoryService, transport),
  tasksReports: createClient(TasksReportsService, transport),
  tasksJira: createClient(TasksJiraService, transport),
  tasksQuality: createClient(TasksQualityService, transport),
  tasksPortfolio: createClient(TasksPortfolioService, transport),
} satisfies Record<string, Client<never> | object>;

export function errorReason(e: unknown): string {
  return e instanceof ConnectError ? (e.metadata.get("x-error-reason") ?? "") : "";
}

let translateReason: (reason: string) => string | undefined = () => undefined;

export function setReasonTranslator(fn: (reason: string) => string | undefined) { translateReason = fn; }

export function errorMessage(e: unknown): string {
  if (!(e instanceof ConnectError)) return String(e);
  const fields: string[] = [];
  e.metadata.forEach((v, k) => { if (k.startsWith("x-error-field-")) fields.push(`${k.slice(14)}: ${decodeURIComponent(v)}`); });
  const reason = errorReason(e);
  const friendly = reason ? translateReason(reason) : undefined;
  if (friendly) return [friendly, ...fields].join(" · ");
  return [reason && `${reason} — ${e.rawMessage}`, !reason && e.rawMessage, ...fields].filter(Boolean).join(" · ");
}

export * from "./gen/copilot/v1/auth_pb";
export * from "./gen/copilot/v1/identity_pb";
export * from "./gen/copilot/v1/providers_pb";
export * from "./gen/copilot/v1/agents_pb";
export * from "./gen/copilot/v1/tools_pb";
export * from "./gen/copilot/v1/runs_pb";
export * from "./gen/copilot/v1/governance_pb";
export * from "./gen/copilot/v1/chat_pb";
export * from "./gen/copilot/v1/threads_pb";
export * from "./gen/copilot/v1/ops_pb";
export * from "./gen/copilot/v1/files_pb";
export * from "./gen/copilot/v1/evals_pb";
export * from "./gen/copilot/v1/knowledge_pb";
export * from "./gen/copilot/v1/context_pb";
export * from "./gen/copilot/v1/tasks_pb";
export * from "./gen/copilot/v1/tasks_access_pb";
export * from "./gen/copilot/v1/tasks_detail_pb";
export * from "./gen/copilot/v1/tasks_github_pb";
export * from "./gen/copilot/v1/tasks_history_pb";
export * from "./gen/copilot/v1/tasks_reports_pb";
export * from "./gen/copilot/v1/tasks_jira_pb";
export * from "./gen/copilot/v1/tasks_quality_pb";
export * from "./gen/copilot/v1/tasks_portfolio_pb";
export * from "./gen/copilot/v1/events_pb";
export * from "./gen/copilot/v1/common_pb";
