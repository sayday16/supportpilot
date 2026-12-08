import { describe, expect, it, vi } from "vitest";
import { WidgetApi, WidgetApiError, type ChatEvent } from "../src/api";
import { sse, streamOf } from "./helpers";

describe("WidgetApi", () => {
  it("sends site key and streams chat events", async () => {
    const fetchFn = vi.fn<typeof fetch>().mockResolvedValue(
      new Response(
        streamOf(
          sse("conversation", { conversationId: "c1" }),
          sse("sources", [{ number: 1, fileName: "faq.md" }]),
          sse("delta", { text: "Hi [1]" }),
          sse("done", { messageId: "m1", inputTokens: 1, outputTokens: 1 }),
        ),
        { status: 200, headers: { "Content-Type": "text/event-stream" } },
      ),
    );
    const api = new WidgetApi("https://api.example.com/", "pk_test", fetchFn);

    const events: ChatEvent[] = [];
    for await (const event of api.chat({ conversationId: null, visitorId: "visitor-1", message: "Hello" })) {
      events.push(event);
    }

    const [url, init] = fetchFn.mock.calls[0];
    expect(url).toBe("https://api.example.com/api/widget/chat");
    expect(init?.method).toBe("POST");
    expect((init?.headers as Record<string, string>)["X-Site-Key"]).toBe("pk_test");
    expect(JSON.parse(init?.body as string)).toEqual({ conversationId: null, visitorId: "visitor-1", message: "Hello" });
    expect(events).toEqual([
      { type: "conversation", conversationId: "c1" },
      { type: "sources", sources: [{ number: 1, fileName: "faq.md" }] },
      { type: "delta", text: "Hi [1]" },
      { type: "done" },
    ]);
  });

  it("throws problem title on error status", async () => {
    const fetchFn = vi.fn<typeof fetch>().mockResolvedValue(
      Response.json({ title: "Origin is not allowed for this site key." }, { status: 403 }),
    );
    const api = new WidgetApi("https://api.example.com", "pk_test", fetchFn);

    const error = await api.getConfig().catch((e: unknown) => e);

    expect(error).toBeInstanceOf(WidgetApiError);
    expect((error as WidgetApiError).status).toBe(403);
    expect((error as WidgetApiError).message).toBe("Origin is not allowed for this site key.");
  });
});
