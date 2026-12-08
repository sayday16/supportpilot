import { TestBed } from '@angular/core/testing';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { AuthService } from '../core/auth.service';
import { ChatApi, ChatApiError, ChatEvent, FETCH } from './chat-api';

function sseResponse(body: string): Response {
  return new Response(body, { status: 200, headers: { 'Content-Type': 'text/event-stream' } });
}

describe('ChatApi', () => {
  const originalFetch = FETCH.fn;
  let auth: {
    token: ReturnType<typeof vi.fn>;
    refresh: ReturnType<typeof vi.fn>;
    expire: ReturnType<typeof vi.fn>;
  };

  beforeEach(() => {
    auth = { token: vi.fn(() => 'access-1'), refresh: vi.fn(), expire: vi.fn() };
    TestBed.configureTestingModule({ providers: [{ provide: AuthService, useValue: auth }] });
  });

  afterEach(() => (FETCH.fn = originalFetch));

  async function collect(api: ChatApi): Promise<ChatEvent[]> {
    const events: ChatEvent[] = [];
    for await (const event of api.send('Hello', null)) {
      events.push(event);
    }
    return events;
  }

  it('streams chat events with the bearer token', async () => {
    const fetchFn = vi.fn(async (_input: RequestInfo, _init?: RequestInit) =>
      sseResponse(
        'event: conversation\ndata: {"conversationId":"c1"}\n\n' +
          'event: sources\ndata: [{"number":1,"fileName":"faq.txt"}]\n\n' +
          'event: delta\ndata: {"text":"Hi"}\n\n' +
          'event: done\ndata: {"messageId":"m1","inputTokens":10,"outputTokens":2}\n\n',
      ),
    );
    FETCH.fn = fetchFn;

    const events = await collect(TestBed.inject(ChatApi));

    expect(events.map((e) => e.type)).toEqual(['conversation', 'sources', 'delta', 'done']);
    expect(events[3]).toEqual({ type: 'done', inputTokens: 10, outputTokens: 2 });
    const init = fetchFn.mock.calls[0][1] as RequestInit;
    expect((init.headers as Record<string, string>)['Authorization']).toBe('Bearer access-1');
    expect(JSON.parse(init.body as string)).toEqual({ conversationId: null, message: 'Hello' });
  });

  it('maps tool events', async () => {
    FETCH.fn = vi.fn(async () =>
      sseResponse(
        'event: tool\ndata: {"name":"get_order_status"}\n\n' +
          'event: delta\ndata: {"text":"Shipped"}\n\n',
      ),
    );

    const events = await collect(TestBed.inject(ChatApi));

    expect(events[0]).toEqual({ type: 'tool', name: 'get_order_status' });
  });

  it('refreshes the token once after 401', async () => {
    auth.refresh.mockResolvedValue(true);
    FETCH.fn = vi
      .fn()
      .mockResolvedValueOnce(new Response(null, { status: 401 }))
      .mockResolvedValueOnce(sseResponse('event: delta\ndata: {"text":"ok"}\n\n'));

    const events = await collect(TestBed.inject(ChatApi));

    expect(auth.refresh).toHaveBeenCalledOnce();
    expect(events).toEqual([{ type: 'delta', text: 'ok' }]);
  });

  it('throws the problem title for failed requests', async () => {
    FETCH.fn = vi.fn(
      async () =>
        new Response(JSON.stringify({ title: 'Conversation not found.' }), { status: 404 }),
    );

    await expect(collect(TestBed.inject(ChatApi))).rejects.toEqual(
      new ChatApiError(404, 'Conversation not found.'),
    );
  });
});
