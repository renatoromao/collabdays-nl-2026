"use client";

import { useEffect, useState } from "react";
import Link from "next/link";
import { MessageSquareText, Plus } from "lucide-react";
import { Button } from "@/components/ui/button";
import { ThemeToggle } from "@/components/theme-toggle";
import type { BackendHealth } from "@/lib/types";
import { cn } from "@/lib/utils";

export function ChatHeader({ onNewConversation }: { onNewConversation: () => void }) {
  const [health, setHealth] = useState<BackendHealth | null>(null);
  const [unreachable, setUnreachable] = useState(false);

  useEffect(() => {
    fetch("/api/health")
      .then((res) => (res.ok ? res.json() : Promise.reject()))
      .then(setHealth)
      .catch(() => setUnreachable(true));
  }, []);

  return (
    <header className="glass sticky top-0 z-10 border-b border-border">
      <div className="mx-auto flex max-w-3xl items-center gap-3 px-4 py-3">
        <Link href="/" className="flex items-center gap-2 font-semibold tracking-tight">
          <MessageSquareText className="size-5 text-primary" />
          <span className="hidden sm:inline">CollabDays NL 2026</span>
        </Link>

        <span
          className={cn(
            "inline-flex items-center gap-1.5 rounded-full border px-2.5 py-0.5 text-[11px] font-medium",
            unreachable
              ? "border-red-500/40 bg-red-500/10 text-red-600 dark:text-red-400"
              : health?.mode === "foundry"
                ? "border-emerald-500/40 bg-emerald-500/10 text-emerald-600 dark:text-emerald-400"
                : "border-amber-500/40 bg-amber-500/10 text-amber-600 dark:text-amber-400",
          )}
        >
          <span className="size-1.5 rounded-full bg-current" />
          {unreachable
            ? "backend offline"
            : health === null
              ? "connecting…"
              : health.mode === "foundry"
                ? `Foundry · ${health.model}`
                : "offline demo mode"}
        </span>

        <div className="ml-auto flex items-center gap-1">
          <Button variant="outline" size="sm" onClick={onNewConversation}>
            <Plus className="size-3.5" />
            New chat
          </Button>
          <ThemeToggle />
        </div>
      </div>
    </header>
  );
}
