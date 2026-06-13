# CollabDays NL 2026 — AI Chat Demo

A two-layer demo: a modern web chat front end talking to a backend built with the **Microsoft Agent Framework**, which orchestrates calls to models hosted in **Microsoft Foundry** (Azure AI Foundry).

---

## 1. Goals & Scope

- **Audience:** CollabDays Netherlands 2026 session attendees — a live, visual demo of "modern AI chat UI + Agent Framework backend + Foundry models."
- **Primary goal:** A polished end‑user chat experience that streams responses from a Foundry‑hosted model through an Agent Framework agent.
- **Non‑goals:** Production auth, multi‑tenant scaling, persistent multi‑user history, RBAC. This is a demo, not a product.

### In scope
- Modern, responsive chat UI (single conversation, streamed responses).
- Backend agent built with Microsoft Agent Framework (.NET or Python — see §6).
- Connection to a Foundry‑deployed model (e.g. GPT‑class) using Foundry endpoint + key/Entra auth.
- Conversation memory within a single session (server‑side thread).
- One or two demo tools the agent can call (e.g. "get current date", "lookup session info") to show tool‑use on stage.
- Local dev story (`docker compose up` or two `npm/dotnet` commands) and a simple Azure deploy path.

### Out of scope (initially)
- User accounts / persistent storage across sessions.
- File upload, voice, image input.
- Production observability stack.

---

## 2. High‑Level Architecture

```
 ┌──────────────────────┐        ┌────────────────────────────┐        ┌───────────────────────┐
 │  Frontend (Next.js)  │  HTTPS │  Backend API               │  HTTPS │  Microsoft Foundry    │
 │  Chat UI + SSE       │ <────> │  Microsoft Agent Framework │ <────> │  (Azure AI Foundry)   │
 │  Streaming tokens    │        │  Agent + Tools + Thread    │        │  Deployed model       │
 └──────────────────────┘        └────────────────────────────┘        └───────────────────────┘
```

- **Transport:** REST + Server‑Sent Events (SSE) for token streaming. WebSockets only if needed.
- **State:** In‑memory thread store keyed by `conversationId` (demo‑grade). Pluggable so it can later be swapped for Redis / Cosmos DB.
- **Secrets:** `.env` locally; Azure Key Vault references in deployed env.

---

## 3. Repository Layout

Monorepo, two top‑level apps + shared docs:

```
collabdays-nl-2026/
├── PLAN.md                  ← this file
├── README.md
├── .gitignore
├── .editorconfig
├── frontend/                ← Next.js (App Router) chat UI
│   ├── app/
│   ├── components/
│   ├── lib/
│   └── package.json
├── backend/                 ← Microsoft Agent Framework service
│   ├── src/
│   ├── tests/
│   └── (csproj or pyproject.toml)
├── infra/                   ← Bicep / azd templates for Foundry + App hosting
└── docs/
    ├── architecture.md
    ├── demo-script.md       ← what to show on stage
    └── setup.md
```

---

## 4. Frontend — Modern Chat UI

### Stack
- **Framework:** Next.js 15 (App Router) + React 19 + TypeScript.
- **Styling:** Tailwind CSS + shadcn/ui components.
- **State:** React Server Components + `useChat`‑style client hook (custom, talking to our SSE endpoint — not tied to a specific vendor SDK).
- **Icons / fonts:** lucide‑react, Geist (or Inter).

### Pages / components
- `/` — landing with a single "Start chat" CTA and a description of the demo.
- `/chat` — full‑height chat view:
  - Conversation list area (assistant + user bubbles, markdown rendering, code blocks with syntax highlight).
  - Streaming indicator (animated dots while tokens arrive).
  - Tool‑call visualization: when the agent invokes a tool, render a collapsible "🔧 Tool: get_current_date" card showing input/output. This is great on stage.
  - Composer with auto‑grow textarea, Enter to send / Shift+Enter newline, stop button while streaming.
  - "New conversation" button (resets `conversationId`).
- Theming: light/dark, default to system. Subtle gradient background, glassy message bubbles, generous whitespace — "modern AI chat" vibe.

### Frontend ↔ Backend contract
- `POST /api/chat`  → starts/continues a turn. Body: `{ conversationId, message }`. Returns SSE stream of events:
  - `token` — partial assistant text.
  - `tool_call` — `{ name, arguments }`.
  - `tool_result` — `{ name, result }`.
  - `done` — `{ messageId }`.
- `POST /api/chat/new` → returns a fresh `conversationId`.
- `GET  /api/health`   → liveness for the demo.

The frontend talks to the backend via a Next.js route handler proxy so the browser never sees backend URLs / keys.

---

## 5. Backend — Microsoft Agent Framework + Foundry

### What the backend does
1. Accepts a chat turn from the frontend.
2. Loads (or creates) an Agent Framework **thread** for the `conversationId`.
3. Sends the user message to an **Agent** configured with:
   - System instructions ("You are the CollabDays NL 2026 demo assistant…").
   - A Foundry‑hosted chat model as the underlying LLM.
   - 1–2 registered tools (functions) so we can demo tool calling.
4. Streams the agent's response back as SSE events.

### Connection to Microsoft Foundry
- Model is **deployed in an Azure AI Foundry project** (e.g. a GPT‑class deployment).
- Backend authenticates with either:
  - **DefaultAzureCredential** (preferred — Entra ID, works locally via `az login` and in Azure via managed identity), or
  - **API key** fallback for the simplest demo path.
- Configuration (env vars):
  - `FOUNDRY_PROJECT_ENDPOINT`
  - `FOUNDRY_MODEL_DEPLOYMENT_NAME`
  - `AZURE_TENANT_ID` / `AZURE_CLIENT_ID` (when using a service principal)
  - `FOUNDRY_API_KEY` (only if key‑based auth is used)

### Tools to register (demo‑friendly)
- `get_current_date()` — trivial, always works, good first tool to show.
- `get_session_info(track: string)` — returns a hard‑coded CollabDays NL 2026 session blurb. Lets us narrate a believable end‑user scenario on stage.

### Endpoints
- `POST /chat` — SSE streaming, mirrors the frontend contract above.
- `POST /chat/new` — returns new `conversationId`.
- `GET  /health`.

---

## 6. Backend language decision

Microsoft Agent Framework ships for both **.NET** and **Python**. Two viable options:

| Option | Pros | Cons |
|---|---|---|
| **.NET (C#, ASP.NET Core Minimal API)** | First‑class Microsoft story, strong typing, great for an MS‑audience demo, easy Azure deploy. | Slightly more ceremony than Python for a quick demo. |
| **Python (FastAPI)** | Fastest to iterate; concise streaming code. | Less "on brand" for a Microsoft conference. |

**Recommendation:** **.NET 9 + ASP.NET Core Minimal API.** Better fit for a Microsoft community audience and pairs naturally with Foundry tooling. This will be confirmed before scaffolding.

---

## 7. Local Dev Experience

- `docker compose up` brings up frontend (`:3000`) and backend (`:5080`).
- Or run natively:
  - `cd backend && dotnet run` (or `uvicorn` for Python).
  - `cd frontend && npm run dev`.
- Single `.env.example` per app, copied to `.env` for first run.
- README has a 5‑step "from zero to chat" section.

---

## 8. Deployment (optional for the demo, nice to have)

- **Foundry:** Model deployment created manually in the Foundry portal (documented in `docs/setup.md`).
- **Hosting:**
  - Frontend → Azure Static Web Apps **or** Vercel.
  - Backend → Azure Container Apps (managed identity → Foundry).
- **IaC:** `infra/` with Bicep + `azd up` workflow. Optional for v1.

---

## 9. Milestones

1. **M0 — Repo bootstrap (this PR):** plan, README skeleton, `.gitignore`, git remote wired to `renatoromao/collabdays-nl-2026`.
2. **M1 — Backend hello‑agent:** Agent Framework agent talking to Foundry, non‑streaming `/chat` endpoint, smoke‑tested with `curl`.
3. **M2 — Streaming:** SSE on `/chat`, token‑by‑token output verified with `curl -N`.
4. **M3 — Frontend chat UI:** Next.js app with composer, message list, streaming hook, dark mode.
5. **M4 — Tool calling:** register `get_current_date` + `get_session_info`, render tool‑call cards in UI.
6. **M5 — Polish:** empty state, error handling, "new conversation" reset, demo script in `docs/demo-script.md`.
7. **M6 — Deploy (optional):** Bicep + `azd up`, Static Web App + Container App.

---

## 10. Open Questions

- Foundry project + model deployment: does one already exist for this demo, or do we need to create one?
- Auth to Foundry: Entra (DefaultAzureCredential) or API key for the demo?
- Final pick: **.NET** or **Python** backend? (Plan currently recommends .NET.)
- Do we want the demo to also showcase **multi‑agent** (e.g. an orchestrator + a specialist) or stay single‑agent for clarity?

These will be resolved before M1.
