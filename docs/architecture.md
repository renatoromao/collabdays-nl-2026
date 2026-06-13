# Architecture

```
 ┌──────────────────────┐        ┌────────────────────────────┐        ┌───────────────────────┐
 │  Frontend (Next.js)  │  HTTPS │  Backend API               │  HTTPS │  Microsoft Foundry    │
 │  Chat UI + SSE       │ <────> │  Microsoft Agent Framework │ <────> │  (Azure AI Foundry)   │
 │  Streaming tokens    │        │  Agent + Tools + Session   │        │  Deployed model       │
 └──────────────────────┘        └────────────────────────────┘        └───────────────────────┘
```

## Flow of one chat turn

1. The browser POSTs `{ conversationId, message }` to the Next.js route handler `/api/chat`.
2. The route handler proxies the request server-side to the backend `POST /chat` — the
   browser never sees the backend URL or any credentials.
3. The backend looks up the conversation's **AgentSession** (in-memory store, keyed by
   `conversationId`) and calls `agent.RunStreamingAsync(message, session)`.
4. The **ChatClientAgent** (Microsoft Agent Framework) sends the conversation to the
   model deployed in Foundry. When the model requests a tool, the framework invokes the
   registered .NET function and loops back to the model automatically.
5. Every update is translated into an SSE event and flushed immediately:

   | Event         | Payload                          | Meaning                          |
   |---------------|----------------------------------|----------------------------------|
   | `token`       | `{ text }`                       | Partial assistant text           |
   | `tool_call`   | `{ callId, name, arguments }`    | Agent invoked a tool             |
   | `tool_result` | `{ callId, name, result }`       | Tool finished                    |
   | `done`        | `{ messageId }`                  | Turn complete                    |
   | `error`       | `{ message }`                    | Something went wrong mid-stream  |

6. The frontend `useChat` hook folds these events into the in-flight assistant message:
   text accumulates, tool calls render as collapsible cards, `done` closes the turn.

## Backend pieces

| Piece | File | Notes |
|---|---|---|
| Endpoints | `backend/src/CollabDays.AgentApi/Program.cs` | `POST /chat` (SSE), `POST /chat/new`, `GET /health` |
| Agent | `Agents/AgentFactory.cs` | `ChatClientAgent` + instructions + 2 tools |
| Tools | `Agents/DemoTools.cs` | `get_current_date`, `get_session_info` |
| MCP tools | `Agents/MsLearnMcpTools.cs` | Connects to the Microsoft Learn MCP server at startup; its tools (`microsoft_docs_search`, …) are `AIFunction`s like the local ones. Connection failure degrades gracefully to local tools only. |
| Offline model | `Agents/OfflineDemoChatClient.cs` | Scripted `IChatClient`; streams canned markdown and emits real tool calls |
| Conversation store | `Conversations/InMemoryConversationStore.cs` | `ConcurrentDictionary` + LRU-ish pruning; behind `IConversationStore` so it can be swapped for Redis/Cosmos |
| SSE | `Streaming/SseWriter.cs` | Named events, JSON payloads, immediate flush |

## Modes

- **Foundry mode** — `FOUNDRY_PROJECT_ENDPOINT` + `FOUNDRY_MODEL_DEPLOYMENT_NAME` set.
  Auth via `DefaultAzureCredential` (preferred) or `FOUNDRY_API_KEY`.
- **Offline demo mode** — no endpoint configured, or `FOUNDRY_OFFLINE=true`. The same
  agent pipeline runs against a scripted chat client: streaming, tool calls and markdown
  all work without any Azure connection. This is both the local-dev default and the
  on-stage fallback if the venue WiFi misbehaves.

The mode is reported by `GET /health` and shown as a badge in the chat header.

## State & scaling honesty

This is a demo. Conversations live in memory in a single backend process; restarting the
backend forgets history (the API adopts unknown conversation ids gracefully, so the UI
keeps working). No auth, no persistence, no multi-instance support — by design (see
PLAN.md §1).
