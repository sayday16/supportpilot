import { describe, expect, it } from "vitest";
import { readSse } from "../src/sse";
import { streamOf } from "./helpers";

async function collect(stream: ReadableStream<Uint8Array>) {
  const messages = [];
  for await (const message of readSse(stream)) {
    messages.push(message);
  }
  return messages;
}

describe("readSse", () => {
  it("parses events split across chunks", async () => {
    const messages = await collect(streamOf("event: del", 'ta\ndata: {"text":"Hel', 'lo"}\n', "\nevent: done\ndata: {}\n\n"));

    expect(messages).toEqual([
      { event: "delta", data: '{"text":"Hello"}' },
      { event: "done", data: "{}" },
    ]);
  });

  it("joins multi-line data and handles CRLF", async () => {
    const messages = await collect(streamOf("data: first\r\ndata: second\r\n\r\n"));

    expect(messages).toEqual([{ event: "message", data: "first\nsecond" }]);
  });

  it("skips comments and blocks without data", async () => {
    const messages = await collect(streamOf(": keep-alive\n\nevent: ping\n\nevent: done\ndata: {}"));

    expect(messages).toEqual([{ event: "done", data: "{}" }]);
  });

  it("decodes multi-byte characters split between chunks", async () => {
    const bytes = new TextEncoder().encode('data: {"text":"Привіт"}\n\n');
    const stream = new ReadableStream<Uint8Array>({
      start(controller) {
        controller.enqueue(bytes.slice(0, 17));
        controller.enqueue(bytes.slice(17));
        controller.close();
      },
    });

    const messages = await collect(stream);

    expect(messages).toEqual([{ event: "message", data: '{"text":"Привіт"}' }]);
  });
});
