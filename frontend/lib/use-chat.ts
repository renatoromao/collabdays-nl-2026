"use client";

import { useCallback, useRef, useState } from "react";
import { readSseStream } from "./sse";
import type { ChatMessage, ChatStatus } from "./types";

let idCounter = 0;
const nextId = () => `msg-${Date.now()}-${++idCounter}`;

/**
 * Client hook implementing the chat contract: POST /api/chat returns an SSE
 * stream of token / tool_call / tool_result / done / error events that we fold
 * into the in-flight assistant message.
 */
export function useChat() {
  const [messages, setMessages] = useState<ChatMessage[]>([]);
  const [status, setStatus] = useState<ChatStatus>("idle");
  const conversationIdRef = useRef<string | null>(null);
  const abortRef = useRef<AbortController | null>(null);

  const patchMessage = (id: string, patch: (m: ChatMessage) => ChatMessage) =>
    setMessages((prev) => prev.map((m) => (m.id === id ? patch(m) : m)));

  const sendMessage = useCallback(async (text: string) => {
    const trimmed = text.trim();
    if (!trimmed || abortRef.current) return; // one turn at a time

    const assistantId = nextId();
    setMessages((prev) => [
      ...prev,
      { id: nextId(), role: "user", content: trimmed, toolCalls: [] },
      { id: assistantId, role: "assistant", content: "", toolCalls: [] },
    ]);
    setStatus("waiting");

    const controller = new AbortController();
    abortRef.current = controller;

    try {
      if (!conversationIdRef.current) {
        const res = await fetch("/api/chat/new", { method: "POST", signal: controller.signal });
        if (!res.ok) throw new Error("Could not start a conversation — is the backend running?");
        conversationIdRef.current = (await res.json()).conversationId;
      }

      const response = await fetch("/api/chat", {
        method: "POST",
        headers: { "content-type": "application/json" },
        body: JSON.stringify({ conversationId: conversationIdRef.current, message: trimmed }),
        signal: controller.signal,
      });

      if (!response.ok || !response.body) {
        throw new Error(`The backend answered with status ${response.status}.`);
      }

      await readSseStream(response.body, (event, data) => {
        const payload = JSON.parse(data);
        switch (event) {
          case "token":
            setStatus("streaming");
            patchMessage(assistantId, (m) => ({ ...m, content: m.content + payload.text }));
            break;
          case "tool_call":
            setStatus("streaming");
            patchMessage(assistantId, (m) => ({
              ...m,
              toolCalls: [
                ...m.toolCalls,
                { callId: payload.callId, name: payload.name, arguments: payload.arguments, status: "running" as const },
              ],
            }));
            break;
          case "tool_result":
            patchMessage(assistantId, (m) => ({
              ...m,
              toolCalls: m.toolCalls.map((tc) =>
                tc.callId === payload.callId ? { ...tc, result: payload.result, status: "done" as const } : tc,
              ),
            }));
            break;
          case "error":
            patchMessage(assistantId, (m) => ({ ...m, error: payload.message }));
            break;
          case "done":
          default:
            break;
        }
      });
    } catch (err) {
      if (err instanceof DOMException && err.name === "AbortError") {
        patchMessage(assistantId, (m) => (m.content ? m : { ...m, content: "*(stopped)*" }));
      } else {
        patchMessage(assistantId, (m) => ({
          ...m,
          error: err instanceof Error ? err.message : "Something went wrong.",
        }));
      }
    } finally {
      abortRef.current = null;
      setStatus("idle");
    }
  }, []);

  const stop = useCallback(() => {
    abortRef.current?.abort();
  }, []);

  const newConversation = useCallback(() => {
    abortRef.current?.abort();
    conversationIdRef.current = null;
    setMessages([]);
    setStatus("idle");
  }, []);

  return { messages, status, sendMessage, stop, newConversation };
}
