import { BACKEND_URL } from "@/lib/backend";

/**
 * Proxies the chat turn to the Agent Framework backend and pipes the SSE
 * stream straight through — the browser never sees the backend URL or keys.
 */
export async function POST(req: Request) {
  let upstream: Response;
  try {
    upstream = await fetch(`${BACKEND_URL}/chat`, {
      method: "POST",
      headers: { "content-type": "application/json" },
      body: await req.text(),
      signal: req.signal, // propagate the Stop button to the backend
      cache: "no-store",
    });
  } catch {
    return Response.json({ error: "Backend unreachable" }, { status: 502 });
  }

  if (!upstream.ok || !upstream.body) {
    const detail = await upstream.text().catch(() => "");
    return new Response(detail || JSON.stringify({ error: `Backend returned ${upstream.status}` }), {
      status: upstream.status,
      headers: { "content-type": upstream.headers.get("content-type") ?? "application/json" },
    });
  }

  return new Response(upstream.body, {
    headers: {
      "content-type": "text/event-stream; charset=utf-8",
      "cache-control": "no-cache, no-store",
    },
  });
}
