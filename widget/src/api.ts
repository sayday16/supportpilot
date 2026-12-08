import { readSse } from "./sse";

export interface WidgetConfig {
  businessName: string;
}

export interface Source {
  number: number;
  fileName: string;
}

export type ChatEvent =
  | { type: "conversation"; conversationId: string }
  | { type: "sources"; sources: Source[] }
  | { type: "delta"; text: string }
  | { type: "done" }
  | { type: "error"; error: string };

export interface ChatRequest {
  conversationId: string | null;
  visitorId: string;
  message: string;
}

export class WidgetApiError extends Error {
  readonly status: number;

  constructor(status: number, message: string) {
    super(message);
    this.name = "WidgetApiError";
    this.status = status;
  }
}

export class WidgetApi {
  private readonly baseUrl: string;
  private readonly siteKey: string;
  private readonly fetchFn: typeof fetch;

  constructor(baseUrl: string, siteKey: string, fetchFn: typeof fetch = (input, init) => fetch(input, init)) {
    this.baseUrl = baseUrl.replace(/\/+$/, "");
    this.siteKey = siteKey;
    this.fetchFn = fetchFn;
  }

  async getConfig(signal?: AbortSignal): Promise<WidgetConfig> {
    const response = await this.fetchFn(`${this.baseUrl}/api/widget/config`, {
      headers: { "X-Site-Key": this.siteKey },
      signal,
    });
    await ensureSuccess(response);
    return (await response.json()) as WidgetConfig;
  }

  async *chat(request: ChatRequest, signal?: AbortSignal): AsyncGenerator<ChatEvent> {
    const response = await this.fetchFn(`${this.baseUrl}/api/widget/chat`, {
      method: "POST",
      headers: {
        "Content-Type": "application/json",
        Accept: "text/event-stream",
        "X-Site-Key": this.siteKey,
      },
      body: JSON.stringify(request),
      signal,
    });
    await ensureSuccess(response);

    if (!response.body) {
      throw new WidgetApiError(response.status, "The response has no body.");
    }

    for await (const message of readSse(response.body)) {
      const event = toChatEvent(message.event, JSON.parse(message.data));
      if (event) {
        yield event;
      }
    }
  }
}

function toChatEvent(type: string, data: Record<string, unknown>): ChatEvent | null {
  switch (type) {
    case "conversation":
      return { type, conversationId: String(data.conversationId) };
    case "sources":
      return { type, sources: data as unknown as Source[] };
    case "delta":
      return { type, text: String(data.text ?? "") };
    case "done":
      return { type };
    case "error":
      return { type, error: String(data.error ?? "") };
    default:
      return null;
  }
}

async function ensureSuccess(response: Response): Promise<void> {
  if (response.ok) {
    return;
  }

  let title = `Request failed with status ${response.status}.`;
  try {
    const problem = (await response.json()) as { title?: string };
    title = problem.title ?? title;
  } catch {
    title = response.statusText || title;
  }

  throw new WidgetApiError(response.status, title);
}
