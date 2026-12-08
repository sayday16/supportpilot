import { Injectable, inject } from '@angular/core';
import { MessageSource } from '../core/api.models';
import { AuthService } from '../core/auth.service';
import { readSse } from '../core/sse';

export type ChatEvent =
  | { type: 'conversation'; conversationId: string }
  | { type: 'sources'; sources: MessageSource[] }
  | { type: 'tool'; name: string }
  | { type: 'delta'; text: string }
  | { type: 'done'; inputTokens: number; outputTokens: number }
  | { type: 'error'; error: string };

export class ChatApiError extends Error {
  constructor(
    readonly status: number,
    message: string,
  ) {
    super(message);
    this.name = 'ChatApiError';
  }
}

export const FETCH = { fn: (input: RequestInfo, init?: RequestInit) => fetch(input, init) };

@Injectable({ providedIn: 'root' })
export class ChatApi {
  private readonly auth = inject(AuthService);

  async *send(
    message: string,
    conversationId: string | null,
    signal?: AbortSignal,
  ): AsyncGenerator<ChatEvent> {
    let response = await this.post(message, conversationId, signal);
    if (response.status === 401 && (await this.auth.refresh())) {
      response = await this.post(message, conversationId, signal);
    }

    if (response.status === 401) {
      void this.auth.expire();
    }

    if (!response.ok || !response.body) {
      throw new ChatApiError(response.status, await problemTitle(response));
    }

    for await (const item of readSse(response.body)) {
      const event = toChatEvent(item.event, JSON.parse(item.data));
      if (event) {
        yield event;
      }
    }
  }

  private post(
    message: string,
    conversationId: string | null,
    signal?: AbortSignal,
  ): Promise<Response> {
    return FETCH.fn('/api/chat', {
      method: 'POST',
      headers: {
        'Content-Type': 'application/json',
        Accept: 'text/event-stream',
        Authorization: `Bearer ${this.auth.token() ?? ''}`,
      },
      body: JSON.stringify({ conversationId, message }),
      signal,
    });
  }
}

function toChatEvent(type: string, data: Record<string, unknown>): ChatEvent | null {
  switch (type) {
    case 'conversation':
      return { type, conversationId: String(data['conversationId']) };
    case 'sources':
      return { type, sources: data as unknown as MessageSource[] };
    case 'tool':
      return { type, name: String(data['name'] ?? '') };
    case 'delta':
      return { type, text: String(data['text'] ?? '') };
    case 'done':
      return {
        type,
        inputTokens: Number(data['inputTokens'] ?? 0),
        outputTokens: Number(data['outputTokens'] ?? 0),
      };
    case 'error':
      return { type, error: String(data['error'] ?? 'The assistant failed to answer.') };
    default:
      return null;
  }
}

async function problemTitle(response: Response): Promise<string> {
  try {
    const problem = (await response.json()) as { title?: string };
    return problem.title ?? `Request failed with status ${response.status}.`;
  } catch {
    return `Request failed with status ${response.status}.`;
  }
}
