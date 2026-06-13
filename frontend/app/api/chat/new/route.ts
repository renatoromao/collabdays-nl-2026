import { BACKEND_URL } from "@/lib/backend";

export async function POST() {
  try {
    const upstream = await fetch(`${BACKEND_URL}/chat/new`, { method: "POST", cache: "no-store" });
    return Response.json(await upstream.json(), { status: upstream.status });
  } catch {
    return Response.json({ error: "Backend unreachable" }, { status: 502 });
  }
}
