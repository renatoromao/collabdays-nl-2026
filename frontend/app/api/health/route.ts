import { BACKEND_URL } from "@/lib/backend";

export async function GET() {
  try {
    const upstream = await fetch(`${BACKEND_URL}/health`, { cache: "no-store" });
    return Response.json(await upstream.json(), { status: upstream.status });
  } catch {
    return Response.json({ error: "Backend unreachable" }, { status: 502 });
  }
}
