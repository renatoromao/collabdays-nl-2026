# Demo script — CollabDays NL 2026

Target: ~8 minutes inside a session. Have the backend + frontend already running.
Decide upfront: live Foundry model (riskier, more impressive) or offline mode (bulletproof).
You can switch with `FOUNDRY_OFFLINE=true` + backend restart at any point.

## 0. Pre-flight (before walking on stage)

- [ ] `curl -s http://localhost:5080/health` → mode is what you expect
- [ ] Frontend open on `/` in a clean browser window, dark mode, ~125% zoom
- [ ] Second terminal visible with backend logs (tool invocations show up there)

## 1. The hook (30s)

Open `/` — landing page. One sentence: *"A chat UI everyone knows, but everything behind
it is Microsoft stack: Agent Framework in .NET talking to a model in Microsoft Foundry."*
Point at the three feature cards. Click **Start chat**.

## 2. Streaming (1 min)

Point at the header badge (green = live Foundry model). Click the
**"What can you do?"** suggestion chip.

> Narrate: tokens are streaming over Server-Sent Events from ASP.NET Core — no polling,
> no WebSockets needed. Markdown renders as it arrives.

## 3. Tool calling — the money shot (3 min)

Type: **"What's on the AI track today?"**

- A 🔧 `get_session_info` card appears *before* the answer — expand it.
- Show input `{ "track": "AI" }` and the output the .NET function returned.
- Narrate: *"The model decided to call a C# function. Agent Framework executed it and
  looped the result back — I wrote zero orchestration code for this."*

Follow up with: **"And what's the date today?"** — second tool, zero-argument, instant.
Bonus: this also demonstrates conversation memory ("the AI track" context carries over
server-side in the AgentSession).

## 4. Show the code (2 min)

Flip to the IDE:

- `backend/src/CollabDays.AgentApi/Agents/DemoTools.cs` — *"a tool is just a C# method
  with a Description attribute"*
- `Agents/AgentFactory.cs` — *"the whole agent is ~15 lines: chat client + instructions
  + tools"*
- `Program.cs` `/chat` endpoint — *"updates come out as one async stream; I translate
  them to SSE events"*

## 4½. MCP — docs on tap (1 min, optional)

Click the **"Search the Microsoft Learn docs"** chip (or type *"What do the docs say
about Semantic Kernel vs Agent Framework?"*).

- A 🔧 `microsoft_docs_search` card appears — expand it: the input is the model's own
  search query, the output is live content from learn.microsoft.com.
- Narrate: *"This tool isn't mine — it comes from Microsoft Learn's public MCP server.
  The backend connected at startup, listed its tools, and handed them to the agent.
  MCP tools and local C# functions are the same thing to the Agent Framework."*

## 5. Markdown / code rendering (1 min)

Type: **"Show me a code example of how you were built"** — syntax-highlighted C# streams in.

## 6. Wrap (30s)

Click **New chat** (state reset), mention the repo is public, and that offline demo mode
means *"this demo literally cannot die on stage — if Azure goes down, a scripted model
takes over and you'd barely notice."* (If feeling brave: kill the backend's network and
prove it.)

## Recovery moves

| Symptom | Move |
|---|---|
| Foundry slow/down | `FOUNDRY_OFFLINE=true` in `backend/.env`, restart backend (~2s), refresh |
| Frontend dies | `npm run dev` again; conversation memory lives in the backend |
| Backend dies | restart it; the UI adopts the old conversation id automatically (history is lost, chat keeps working) |
| Total chaos | `docker compose up` — both apps, offline mode, no dependencies |
