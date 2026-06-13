export interface ToolCall {
  callId: string;
  name: string;
  arguments: string;
  result?: string;
  status: "running" | "done";
}

export interface ChatMessage {
  id: string;
  role: "user" | "assistant";
  content: string;
  toolCalls: ToolCall[];
  error?: string;
}

/**
 * idle      — nothing in flight
 * waiting   — turn submitted, no event received yet (show typing dots)
 * streaming — events arriving
 */
export type ChatStatus = "idle" | "waiting" | "streaming";

export interface BackendHealth {
  status: string;
  mode: "offline" | "foundry";
  model: string;
}
