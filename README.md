# CollabDays NL 2026 — AI Chat Demo

A modern web chat that streams responses from a **Microsoft Agent Framework** agent
(.NET 9) backed by a model hosted in **Microsoft Foundry** (Azure AI Foundry) — built as
a live demo for CollabDays Netherlands 2026.

```
 Next.js 15 chat UI  ──SSE──▶  ASP.NET Core + Agent Framework  ──▶  Foundry model
 (streaming, tool cards)       (agent, tools, sessions)             (gpt-4o etc.)
```

**Highlights**

- 🔁 Token-by-token streaming over Server-Sent Events
- 🔧 Live tool calling (`get_current_date`, `get_session_info`) rendered as collapsible cards
- 📚 **Microsoft Learn MCP**: the agent connects to `https://learn.microsoft.com/api/mcp`
  and can search official docs (`microsoft_docs_search`, `microsoft_docs_fetch`)
- 🧠 Server-side conversation memory (Agent Framework sessions)
- 🌗 Light/dark theme, markdown + syntax highlighting, stop button, suggestion chips
- 🔌 **Offline demo mode**: no Azure configured → a scripted model streams canned replies
  through the *same* agent pipeline. Zero-setup local dev and a WiFi-proof stage fallback.

## From zero to chat in 5 steps

```bash
# 1. clone
git clone https://github.com/renatoromao/collabdays-nl-2026.git && cd collabdays-nl-2026

# 2. start the backend (offline demo mode — no Azure needed)
cd backend && dotnet run --project src/CollabDays.AgentApi

# 3. in a second terminal: install + start the frontend
cd frontend && npm install && npm run dev

# 4. open the app
open http://localhost:3000

# 5. (optional) connect a real Foundry model
cp backend/.env.example backend/.env   # fill in FOUNDRY_* values — see docs/setup.md
```

Or with Docker: `docker compose up --build` (frontend :3000, backend :5080).

## Repository layout

```
├── frontend/      Next.js 15 (App Router) chat UI — Tailwind v4, React 19
├── backend/       ASP.NET Core 9 Minimal API — Microsoft Agent Framework
│   ├── src/CollabDays.AgentApi/
│   └── tests/     xunit suite incl. SSE integration tests (run: dotnet test)
├── docs/
│   ├── architecture.md   How a chat turn flows through the stack
│   ├── setup.md          Foundry setup, auth options, troubleshooting
│   └── demo-script.md    What to show on stage, with recovery moves
├── docker-compose.yml
└── PLAN.md        Original build plan
```

## Configuration

| Variable | Where | Purpose |
|---|---|---|
| `FOUNDRY_PROJECT_ENDPOINT` | `backend/.env` | Azure OpenAI endpoint of your Foundry resource |
| `FOUNDRY_MODEL_DEPLOYMENT_NAME` | `backend/.env` | Model deployment name (e.g. `gpt-4o`) |
| `FOUNDRY_API_KEY` | `backend/.env` | Optional — omit to use Entra ID (`az login`) |
| `FOUNDRY_OFFLINE` | `backend/.env` | `true` forces scripted offline mode |
| `MSLEARN_MCP_ENABLED` | `backend/.env` | `false` disables the Microsoft Learn docs tools (default on) |
| `MSLEARN_MCP_ENDPOINT` | `backend/.env` | Override the MCP server URL (default `https://learn.microsoft.com/api/mcp`) |
| `BACKEND_URL` | `frontend/.env` | Backend address for the server-side proxy (default `http://localhost:5080`) |

No `FOUNDRY_*` config at all is valid: the backend boots in offline demo mode and the
chat header shows an amber badge.

## API contract (backend)

- `POST /chat/new` → `{ conversationId }`
- `POST /chat` body `{ conversationId, message }` → SSE stream of
  `token` / `tool_call` / `tool_result` / `done` / `error` events
- `GET /health` → `{ status, mode, model }`

The browser only ever talks to the Next.js proxy routes under `/api/*`.

## Tests

```bash
cd backend && dotnet test     # 18 tests: tools, conversation store, SSE integration
cd frontend && npm run build  # type-checks and builds the UI
```

---

Demo-grade by design: in-memory state, no auth, single instance. See
[docs/architecture.md](docs/architecture.md) for what would change for production.
