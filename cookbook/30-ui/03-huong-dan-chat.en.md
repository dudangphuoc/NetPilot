# 30/03 — Using Chat (English)

English twin of [03-huong-dan-chat.md](03-huong-dan-chat.md), shown at `/guide` when the page is in English. Change both
files together.

## 1. Getting started

1. Open the home page and press **Start chatting** (or go straight to `/chat/`).
2. Sign in with your email and password. No account yet: press **Create account** (when the server allows sign-up) —
   you get your own workspace right away.
3. Type a question and press **Enter** (Shift+Enter for a new line).

By default you talk to the **self-selecting expert**: depending on the question it loads the right group of tools
(read files, create reports, process images, search the knowledge base, time and weather…) and answers.

## 2. Ask and attach

- **Attach files** with 📎, drag-and-drop or paste: PDF, Word, Excel, PowerPoint, CSV, images, archives. The assistant
  reads them, builds tables, draws charts, creates reports (docx, pdf, xlsx…) and gives the files back to download.
- **Workspace knowledge base**: answers based on internal documents carry **source chips** `[1]` — click to see the
  excerpt.
- **Pick a model** with the model chip next to the composer (the system's, the workspace's, or your own key).
- **Stop** at any time with ■ (or Esc); what was already answered is kept.

## 3. See what the assistant is doing

| You see | It means |
|---|---|
| "Used `tool name` (0.4 s)" | The assistant called a tool; open it to see the arguments and the result |
| "Thinking…" | The model's reasoning (collapsible) |
| **Approval card** | An action with side effects (send, delete, close a ticket…) needs you to **Approve / Reject / Edit** first |
| Error card with a code | For example `PROVIDER_KEY_INVALID`: the key expired — change it and retry |

Closing the tab while the assistant works is fine: the work keeps running on the server, reopen the conversation to see
the result. Conversations waiting for your approval show a **yellow dot** in the sidebar.

## 4. Edit, regenerate, rate

- **Edit a question** and send it again: a new branch is created, the old one is kept (‹ 1/2 › to switch).
- **Regenerate** an answer, optionally with another model.
- 👍 / 👎 with a reason: helps the operators improve the assistant.
- Sidebar: search, pin, rename, archive conversations. **Ctrl/⌘+K** to search quickly.

## 5. Your own key or plan

Go to **Account → My keys**:

- **Add an API key** (OpenAI, Anthropic, DeepSeek, Gemini, OpenRouter…): your key is used before the workspace's and the
  system's, it is encrypted and only its last 4 characters are shown.
- **Connect GitHub Copilot**: use your own Copilot plan (Free included) instead of an API key — when the server has the
  connector turned on.
- Claude Pro/Max, Antigravity, Codex: these vendors do not allow their plan sign-in in other services, so use an
  **API key**.

## 6. Use Copilot from Claude Code, Codex, Antigravity

Already at home in Claude Code or Codex? Let them use the **workspace's tools and knowledge** over MCP:

1. **My keys → Use Copilot from Claude Code, Codex, Antigravity** → pick the app → **Create a key**.
2. Copy the configuration shown (only once) into the app. For example Claude Code:
   `claude mcp add --transport http copilot https://api.<domain>/mcp --header "Authorization: Bearer cpk_…"`
3. The model runs in your app, on your plan; Copilot provides the tools, applies the rules and records every call.

- **Claude Desktop** needs no key: Settings → Connectors → Add custom connector, paste `https://api.<domain>/mcp`, sign
  in to Copilot and pick the workspace when asked.
- Actions that need approval show an **approval card** at the bottom right of Chat; approve within ~2 minutes and the
  app carries on, otherwise it gets an error.
- Questions about internal documents: the app calls the `ask_agent` tool (the workspace's expert answers, with sources).
- To also keep the questions and answers: copy the hook configuration shown with the key (Claude Code, Codex).
- **Your team's shared context** (rules, skills, conventions) is available in the app, no per-machine copies:
  - `context://…` resources: attach a rule or skill to the conversation.
  - Skill prompts: each skill is a prompt with a `task` field for what you want done.
  - `context_search`, `context_get` tools: the app finds and reads the right item when needed.
  You only see shared context, your key's workspace context, and your own.

## 7. FAQ

| Question | Answer |
|---|---|
| Where is my data? | On your organisation's Copilot server (its own database and file store), not sent to third parties other than the model you choose. |
| Who sees my conversations? | Only you. Administrators can see operational logs (runs, tool calls) to support and control the system. |
| Why does the assistant ask for approval? | The workspace rules require a person to confirm actions with side effects. |
| Answers are slow? | The in-house model runs on a dedicated GPU; pick another model in the model chip if you need speed. |
