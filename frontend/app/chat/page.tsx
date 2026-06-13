import type { Metadata } from "next";
import { ChatView } from "@/components/chat/chat-view";

export const metadata: Metadata = {
  title: "Chat — CollabDays NL 2026",
};

export default function ChatPage() {
  return <ChatView />;
}
