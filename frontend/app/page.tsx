import Link from "next/link";
import { ArrowRight, Cloud, MessageSquareText, Wrench, Zap } from "lucide-react";
import { buttonVariants } from "@/components/ui/button";
import { cn } from "@/lib/utils";

const features = [
  {
    icon: Zap,
    title: "Token streaming",
    description: "Responses arrive word by word over Server-Sent Events — no spinners, no waiting.",
  },
  {
    icon: Wrench,
    title: "Live tool calls",
    description: "Watch the agent invoke .NET functions on stage, with inputs and outputs rendered as cards.",
  },
  {
    icon: Cloud,
    title: "Foundry models",
    description: "A Microsoft Agent Framework agent orchestrating a model deployed in Microsoft Foundry.",
  },
];

export default function LandingPage() {
  return (
    <main className="mx-auto flex min-h-dvh max-w-4xl flex-col items-center justify-center gap-12 px-6 py-16 text-center">
      <div className="flex flex-col items-center gap-6">
        <span className="glass inline-flex items-center gap-2 rounded-full border border-border px-4 py-1.5 text-xs font-medium text-muted-foreground">
          <MessageSquareText className="size-3.5 text-primary" />
          CollabDays Netherlands 2026 — live demo
        </span>

        <h1 className="text-balance bg-gradient-to-br from-foreground via-foreground to-primary bg-clip-text text-5xl font-semibold tracking-tight text-transparent sm:text-6xl">
          Chat with the
          <br />
          Microsoft Agent Framework
        </h1>

        <p className="max-w-xl text-pretty text-base text-muted-foreground sm:text-lg">
          A modern chat experience streaming straight from an Agent Framework backend and a model
          hosted in Microsoft Foundry. Three layers, one stream — built live for CollabDays NL.
        </p>

        <Link href="/chat" className={cn(buttonVariants({ size: "lg" }), "group mt-2")}>
          Start chat
          <ArrowRight className="size-4 transition-transform group-hover:translate-x-0.5" />
        </Link>
      </div>

      <div className="grid w-full gap-4 sm:grid-cols-3">
        {features.map(({ icon: Icon, title, description }) => (
          <div key={title} className="glass rounded-2xl border border-border p-5 text-left">
            <Icon className="mb-3 size-5 text-primary" />
            <h2 className="text-sm font-semibold">{title}</h2>
            <p className="mt-1 text-sm text-muted-foreground">{description}</p>
          </div>
        ))}
      </div>

      <p className="text-xs text-muted-foreground">
        Next.js 15 · ASP.NET Core 9 · Microsoft Agent Framework · Azure AI Foundry
      </p>
    </main>
  );
}
