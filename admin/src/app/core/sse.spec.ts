import { describe, expect, it } from 'vitest';
import { SseMessage, readSse } from './sse';

function streamOf(...chunks: string[]): ReadableStream<Uint8Array> {
  const encoder = new TextEncoder();
  return new ReadableStream({
    start(controller) {
      chunks.forEach((chunk) => controller.enqueue(encoder.encode(chunk)));
      controller.close();
    },
  });
}

async function collect(stream: ReadableStream<Uint8Array>): Promise<SseMessage[]> {
  const messages: SseMessage[] = [];
  for await (const message of readSse(stream)) {
    messages.push(message);
  }
  return messages;
}

describe('readSse', () => {
  it('parses events split across chunks', async () => {
    const messages = await collect(
      streamOf('event: delta\nda', 'ta: {"text":"Hi"}\n\nevent: done\ndata: {}\n\n'),
    );

    expect(messages).toEqual([
      { event: 'delta', data: '{"text":"Hi"}' },
      { event: 'done', data: '{}' },
    ]);
  });

  it('handles CRLF, comments and a final event without blank line', async () => {
    const messages = await collect(streamOf(': ping\r\n\r\nevent: delta\r\ndata: a\r\ndata: b'));

    expect(messages).toEqual([{ event: 'delta', data: 'a\nb' }]);
  });
});
