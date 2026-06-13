# Setup

## Prerequisites

- .NET SDK 9.0+
- Node.js 22+
- (Foundry mode only) An Azure subscription with access to Azure AI Foundry
- (Docker path only) Docker Desktop

## 1. Run it with zero Azure setup (offline demo mode)

```bash
# terminal 1 — backend on :5080
cd backend
dotnet run --project src/CollabDays.AgentApi

# terminal 2 — frontend on :3000
cd frontend
npm install
npm run dev
```

Open http://localhost:3000. The chat header shows an amber **offline demo mode** badge —
scripted replies, but real streaming, real tool invocation, real UI.

## 2. Connect a real Foundry model

### Create the model deployment (once, in the portal)

1. Go to [Microsoft Foundry portal](https://ai.azure.com) and create (or open) a project.
2. Under **Models + endpoints**, deploy a chat model (e.g. `gpt-4o` or `gpt-4o-mini`).
   Note the **deployment name**.
3. On the project/resource overview, copy the **Azure OpenAI endpoint**
   (looks like `https://<resource>.openai.azure.com`).

### Configure the backend

```bash
cd backend
cp .env.example .env
```

Fill in:

```dotenv
FOUNDRY_PROJECT_ENDPOINT=https://<your-resource>.openai.azure.com
FOUNDRY_MODEL_DEPLOYMENT_NAME=gpt-4o
```

### Choose your auth

**Option A — Entra ID (recommended).** Leave `FOUNDRY_API_KEY` empty and sign in:

```bash
az login
```

Your identity needs the **Cognitive Services OpenAI User** role on the Foundry resource.
In Azure, the same code uses the app's managed identity automatically
(`DefaultAzureCredential`).

**Option B — API key (fastest).** Copy a key from the Foundry resource's
**Keys and endpoint** page into `FOUNDRY_API_KEY`.

Restart the backend; the header badge flips to green **Foundry · gpt-4o**.

## 3. Docker

```bash
docker compose up --build
```

Frontend on :3000, backend on :5080. Without configuration it runs in offline demo mode.
For Foundry mode, create a `.env` next to `docker-compose.yml` with the same
`FOUNDRY_*` variables (compose forwards them to the backend container). Note that
`az login` credentials are not available inside containers — use an API key, or run the
backend natively for Entra auth.

## Environment variables

| Variable | Required | Purpose |
|---|---|---|
| `FOUNDRY_PROJECT_ENDPOINT` | Foundry mode | Azure OpenAI endpoint of the Foundry resource |
| `FOUNDRY_MODEL_DEPLOYMENT_NAME` | Foundry mode | Chat model deployment name |
| `FOUNDRY_API_KEY` | optional | Key auth; omit to use `DefaultAzureCredential` |
| `FOUNDRY_OFFLINE` | optional | `true` forces scripted offline mode (stage fallback) |
| `MSLEARN_MCP_ENABLED` | optional | `false` disables the Microsoft Learn MCP docs tools (default `true`) |
| `MSLEARN_MCP_ENDPOINT` | optional | Alternate MCP server URL (default `https://learn.microsoft.com/api/mcp`) |
| `BACKEND_URL` | frontend | Where the Next.js proxy finds the backend (default `http://localhost:5080`) |

## Troubleshooting

- **Badge says "backend offline"** — the backend isn't running on `BACKEND_URL`
  (default `http://localhost:5080`). Start it, then refresh.
- **401 Unauthorized with the message "audience is incorrect (https://ai.azure.com)"** —
  you configured the Foundry *project* endpoint
  (`https://<res>.services.ai.azure.com/api/projects/<name>`). That route wants a
  different token audience than the OpenAI client sends. The backend now strips the
  path automatically; on older builds, use the resource endpoint
  (`https://<res>.openai.azure.com`) instead.
- **401/403 from Foundry** — Entra path: check `az login` is on the tenant that hosts
  the Foundry resource (`az account show`) and that you have a data-plane role
  (*Cognitive Services OpenAI User*, *Azure AI User* or similar) on the resource —
  subscription Owner alone is control-plane only. Key path: re-copy the key.
- **404 deployment not found** — `FOUNDRY_MODEL_DEPLOYMENT_NAME` must match the
  deployment name in the Foundry portal exactly (not the model name).
- **Demo about to start and Azure is down?** — set `FOUNDRY_OFFLINE=true`, restart the
  backend, carry on. The audience still sees streaming and tool calls.

## Verify the backend with curl

```bash
curl -s http://localhost:5080/health
ID=$(curl -s -X POST http://localhost:5080/chat/new | jq -r .conversationId)
curl -N -X POST http://localhost:5080/chat \
  -H 'content-type: application/json' \
  -d "{\"conversationId\":\"$ID\",\"message\":\"What sessions are on the AI track?\"}"
```

You should see `tool_call`, `tool_result`, a stream of `token` events and a final `done`.
