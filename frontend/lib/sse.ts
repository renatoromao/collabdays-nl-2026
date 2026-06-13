/**
 * Reads a fetch() response body as a Server-Sent Events stream and invokes
 * `onEvent` for every complete `event:`/`data:` block. We can't use
 * EventSource because the chat endpoint is a POST.
 */
export async function readSseStream(
  stream: ReadableStream<Uint8Array>,
  onEvent: (event: string, data: string) => void,
): Promise<void> {
  const reader = stream.getReader();
  const decoder = new TextDecoder();
  let buffer = "";

  try {
    for (;;) {
      const { done, value } = await reader.read();
      if (done) break;
      buffer += decoder.decode(value, { stream: true });

      let separator;
      while ((separator = buffer.indexOf("\n\n")) !== -1) {
        const block = buffer.slice(0, separator);
        buffer = buffer.slice(separator + 2);
        dispatchBlock(block, onEvent);
      }
    }
    // Trailing block without final blank line (defensive — servers should not produce this).
    if (buffer.trim()) dispatchBlock(buffer, onEvent);
  } finally {
    reader.releaseLock();
  }
}

function dispatchBlock(block: string, onEvent: (event: string, data: string) => void): void {
  let event = "message";
  const dataLines: string[] = [];

  for (const line of block.split("\n")) {
    if (line.startsWith("event:")) {
      event = line.slice("event:".length).trim();
    } else if (line.startsWith("data:")) {
      dataLines.push(line.slice("data:".length).replace(/^ /, ""));
    }
  }

  if (dataLines.length > 0) {
    onEvent(event, dataLines.join("\n"));
  }
}
