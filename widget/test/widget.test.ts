import { afterEach, describe, expect, it, vi } from "vitest";
import { WidgetApi, WidgetApiError, type ChatEvent, type ChatRequest } from "../src/api";
import { ChatWidget } from "../src/widget";

class FakeApi extends WidgetApi {
  readonly requests: ChatRequest[] = [];
  private readonly replies: Array<ChatEvent[] | Error>;

  constructor(...replies: Array<ChatEvent[] | Error>) {
    super("https://api.example.com", "pk_test", vi.fn());
    this.replies = replies;
  }

  override getConfig() {
    return Promise.resolve({ businessName: "Coffee shop" });
  }

  override async *chat(request: ChatRequest): AsyncGenerator<ChatEvent> {
    this.requests.push(request);
    const reply = this.replies.shift() ?? [];
    if (reply instanceof Error) {
      throw reply;
    }
    yield* reply;
  }
}

const answer: ChatEvent[] = [
  { type: "conversation", conversationId: "c1" },
  { type: "sources", sources: [{ number: 1, fileName: "delivery.md" }, { number: 2, fileName: "returns.md" }] },
  { type: "delta", text: "Delivery costs " },
  { type: "delta", text: "50 UAH [1]." },
  { type: "done" },
];

function mount(api: WidgetApi) {
  const widget = new ChatWidget({ api, visitorId: "visitor-1", greeting: "Hi!" });
  widget.mount();
  const root = widget.host.shadowRoot!;
  return { widget, root, query: (selector: string) => root.querySelector<HTMLElement>(selector)! };
}

describe("ChatWidget", () => {
  afterEach(() => {
    document.body.innerHTML = "";
  });

  it("renders inside shadow root and toggles the panel", async () => {
    const { widget, root, query } = mount(new FakeApi());

    expect(document.body.querySelector(".panel")).toBeNull();
    expect(root.querySelector("style")).not.toBeNull();
    expect(widget.isOpen).toBe(false);

    query(".launcher").click();
    await vi.waitFor(() => expect(query(".title").textContent).toBe("Coffee shop"));

    expect(widget.isOpen).toBe(true);
    expect(query(".message.assistant").textContent).toBe("Hi!");
  });

  it("streams the answer and shows cited sources", async () => {
    const api = new FakeApi(answer, answer);
    const { widget, root } = mount(api);

    await widget.ask("How much is delivery?");
    await widget.ask("And returns?");

    const bubbles = [...root.querySelectorAll(".message")].map((node) => node.textContent);
    expect(bubbles).toEqual([
      "Hi!",
      "How much is delivery?",
      "Delivery costs 50 UAH [1].Sources: [1] delivery.md",
      "And returns?",
      "Delivery costs 50 UAH [1].Sources: [1] delivery.md",
    ]);
    expect(api.requests.map((r) => r.conversationId)).toEqual([null, "c1"]);
    expect(api.requests[0].visitorId).toBe("visitor-1");
  });

  it("renders text without interpreting html", async () => {
    const { widget, root } = mount(new FakeApi([{ type: "delta", text: "<img src=x onerror=alert(1)>" }, { type: "done" }]));

    await widget.ask("<b>hi</b>");

    expect(root.querySelector("img")).toBeNull();
    expect(root.querySelector("b")).toBeNull();
  });

  it("shows a friendly error when the origin is rejected", async () => {
    const { widget, query } = mount(new FakeApi(new WidgetApiError(403, "Origin is not allowed for this site key.")));

    await widget.ask("Hello");

    expect(query(".message.error").textContent).toBe("This chat is not available on this website.");
    expect((query(".send") as HTMLButtonElement).disabled).toBe(false);
  });

  it("shows the server message when a limit is reached", async () => {
    const { widget, query } = mount(new FakeApi(new WidgetApiError(429, "Too many requests. Please wait a minute and try again.")));

    await widget.ask("Hello");

    expect(query(".message.error").textContent).toBe("Too many requests. Please wait a minute and try again.");
  });
});
