"use client";

import { useChat } from "@/lib/use-chat";
import { ChatHeader } from "./chat-header";
import { Composer } from "./composer";
import { EmptyState } from "./empty-state";
import { MessageList } from "./message-list";

export function ChatView() {
  const { messages, status, sendMessage, stop, newConversation } = useChat();

  return (
    <div className="flex h-dvh flex-col">
      <ChatHeader onNewConversation={newConversation} />

      <div className="min-h-0 flex-1">
        {messages.length === 0 ? (
          <EmptyState onPick={sendMessage} />
        ) : (
          <MessageList messages={messages} status={status} />
        )}
      </div>

      <div className="mx-auto w-full max-w-3xl px-4 pb-4">
        <Composer status={status} onSend={sendMessage} onStop={stop} />
      </div>
    </div>
  );
}
