import { TriangleAlert } from "lucide-react";
import type { ChatMessage } from "@/lib/types";
import { cn } from "@/lib/utils";
import { Markdown } from "./markdown";
import { ToolCallCard } from "./tool-call-card";
import { TypingIndicator } from "./typing-indicator";

interface MessageBubbleProps {
  message: ChatMessage;
  /** True while this (assistant) message is the one currently being streamed. */
  active: boolean;
  waiting: boolean;
}

export function MessageBubble({ message, active, waiting }: MessageBubbleProps) {
  const isUser = message.role === "user";

  if (isUser) {
    return (
      <div className="flex justify-end">
        <div className="max-w-[85%] rounded-2xl rounded-br-md bg-primary px-4 py-2.5 text-sm leading-relaxed text-primary-foreground shadow-sm sm:max-w-[70%]">
          <p className="whitespace-pre-wrap">{message.content}</p>
        </div>
      </div>
    );
  }

  return (
    <div className="flex justify-start">
      <div className="glass max-w-[95%] space-y-2 rounded-2xl rounded-bl-md border border-border px-4 py-3 shadow-sm sm:max-w-[85%]">
        {message.toolCalls.map((toolCall) => (
          <ToolCallCard key={toolCall.callId} toolCall={toolCall} />
        ))}

        {message.content ? (
          <Markdown className={cn(active && "streaming-caret")}>{message.content}</Markdown>
        ) : (
          active && waiting && message.toolCalls.length === 0 && <TypingIndicator />
        )}

        {message.error && (
          <p className="flex items-start gap-2 rounded-lg border border-red-500/30 bg-red-500/10 px-3 py-2 text-xs text-red-600 dark:text-red-400">
            <TriangleAlert className="mt-0.5 size-3.5 shrink-0" />
            {message.error}
          </p>
        )}
      </div>
    </div>
  );
}
