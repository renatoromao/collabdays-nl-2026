"use client";

import { BookOpen, CalendarDays, Code2, Sparkles, Wrench } from "lucide-react";

const suggestions = [
  { icon: Sparkles, label: "What can you do?", prompt: "What can you do?" },
  { icon: CalendarDays, label: "What's on the AI track?", prompt: "What sessions are on the AI track?" },
  { icon: Wrench, label: "What's the date today?", prompt: "What's the date today?" },
  { icon: Code2, label: "Show me a code example", prompt: "Show me a code example of how you were built." },
  {
    icon: BookOpen,
    label: "Search the Microsoft Learn docs",
    prompt: "Search the Microsoft Learn docs: what is the Microsoft Agent Framework?",
  },
];

export function EmptyState({ onPick }: { onPick: (prompt: string) => void }) {
  return (
    <div className="flex h-full flex-col items-center justify-center gap-8 px-6 text-center">
      <div className="space-y-3">
        <div className="mx-auto flex size-12 items-center justify-center rounded-2xl bg-primary/10">
          <Sparkles className="size-6 text-primary" />
        </div>
        <h2 className="text-xl font-semibold">Ask me anything</h2>
        <p className="max-w-sm text-sm text-muted-foreground">
          I'm an Agent Framework agent streaming live from Microsoft Foundry. Tool calls included.
        </p>
      </div>

      <div className="grid w-full max-w-md gap-2 sm:grid-cols-2">
        {suggestions.map(({ icon: Icon, label, prompt }) => (
          <button
            key={label}
            type="button"
            onClick={() => onPick(prompt)}
            className="glass flex items-center gap-2.5 rounded-xl border border-border px-3.5 py-3 text-left text-sm transition-colors hover:border-primary/40 hover:bg-accent/50"
          >
            <Icon className="size-4 shrink-0 text-primary" />
            {label}
          </button>
        ))}
      </div>
    </div>
  );
}
