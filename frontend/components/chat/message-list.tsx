"use client";

import { useEffect, useRef } from "react";
import type { ChatMessage, ChatStatus } from "@/lib/types";
import { MessageBubble } from "./message-bubble";

export function MessageList({ messages, status }: { messages: ChatMessage[]; status: ChatStatus }) {
  const containerRef = useRef<HTMLDivElement>(null);
  const stickToBottomRef = useRef(true);

  // Follow the stream, but stop following when the user scrolls up to read.
  useEffect(() => {
    const el = containerRef.current;
    if (el && stickToBottomRef.current) {
      el.scrollTop = el.scrollHeight;
    }
  }, [messages]);

  const handleScroll = () => {
    const el = containerRef.current;
    if (!el) return;
    stickToBottomRef.current = el.scrollHeight - el.scrollTop - el.clientHeight < 120;
  };

  const lastMessage = messages[messages.length - 1];

  return (
    <div ref={containerRef} onScroll={handleScroll} className="chat-scroll h-full overflow-y-auto">
      <div className="mx-auto flex max-w-3xl flex-col gap-4 px-4 py-6">
        {messages.map((message) => (
          <MessageBubble
            key={message.id}
            message={message}
            active={status !== "idle" && message === lastMessage && message.role === "assistant"}
            waiting={status === "waiting"}
          />
        ))}
      </div>
    </div>
  );
}
