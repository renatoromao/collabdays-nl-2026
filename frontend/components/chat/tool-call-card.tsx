"use client";

import { useState } from "react";
import { Check, ChevronDown, Loader2, Wrench } from "lucide-react";
import type { ToolCall } from "@/lib/types";
import { cn } from "@/lib/utils";

function prettyJson(raw: string): string {
  try {
    return JSON.stringify(JSON.parse(raw), null, 2);
  } catch {
    return raw;
  }
}

/** Collapsible "🔧 tool" card — the on-stage star of the tool-calling demo. */
export function ToolCallCard({ toolCall }: { toolCall: ToolCall }) {
  const [open, setOpen] = useState(false);
  const running = toolCall.status === "running";

  return (
    <div className="glass overflow-hidden rounded-xl border border-border text-sm">
      <button
        type="button"
        onClick={() => setOpen((o) => !o)}
        className="flex w-full items-center gap-2 px-3 py-2 text-left transition-colors hover:bg-accent/50"
        aria-expanded={open}
      >
        <Wrench className="size-3.5 text-primary" />
        <span className="font-mono text-xs font-medium">{toolCall.name}</span>
        {running ? (
          <Loader2 className="size-3.5 animate-spin text-muted-foreground" />
        ) : (
          <Check className="size-3.5 text-emerald-500" />
        )}
        <span className="ml-auto flex items-center gap-1 text-xs text-muted-foreground">
          {running ? "running…" : "done"}
          <ChevronDown className={cn("size-3.5 transition-transform", open && "rotate-180")} />
        </span>
      </button>

      {open && (
        <div className="space-y-2 border-t border-border px-3 py-2">
          <div>
            <p className="mb-1 text-[11px] font-medium uppercase tracking-wide text-muted-foreground">
              Input
            </p>
            <pre className="overflow-x-auto rounded-lg bg-muted p-2 font-mono text-xs">
              {prettyJson(toolCall.arguments) || "{}"}
            </pre>
          </div>
          {toolCall.result !== undefined && (
            <div>
              <p className="mb-1 text-[11px] font-medium uppercase tracking-wide text-muted-foreground">
                Output
              </p>
              <pre className="overflow-x-auto whitespace-pre-wrap rounded-lg bg-muted p-2 font-mono text-xs">
                {toolCall.result}
              </pre>
            </div>
          )}
        </div>
      )}
    </div>
  );
}
