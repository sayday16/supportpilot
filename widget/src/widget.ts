import { WidgetApi, WidgetApiError, type Source } from "./api";
import { styles } from "./styles";

export interface WidgetOptions {
  api: WidgetApi;
  visitorId: string;
  title?: string;
  greeting?: string;
}

const closeIcon =
  '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2.5" stroke-linecap="round" aria-hidden="true"><path d="M6 6l12 12M18 6L6 18"/></svg>';

const chatIcon =
  '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true"><path d="M21 15a2 2 0 0 1-2 2H7l-4 4V5a2 2 0 0 1 2-2h14a2 2 0 0 1 2 2z"/></svg>';

export class ChatWidget {
  readonly host: HTMLElement;
  private readonly options: WidgetOptions;
  private readonly panel: HTMLElement;
  private readonly title: HTMLElement;
  private readonly messages: HTMLElement;
  private readonly form: HTMLFormElement;
  private readonly input: HTMLInputElement;
  private readonly send: HTMLButtonElement;
  private conversationId: string | null = null;
  private abort: AbortController | null = null;
  private configLoaded = false;

  constructor(options: WidgetOptions) {
    this.options = options;
    this.host = document.createElement("div");
    this.host.setAttribute("data-supportpilot", "");
    const root = this.host.attachShadow({ mode: "open" });

    const style = document.createElement("style");
    style.textContent = styles;

    const launcher = element("button", "launcher");
    launcher.type = "button";
    launcher.setAttribute("aria-label", "Open chat");
    launcher.innerHTML = chatIcon;

    this.panel = element("section", "panel");
    this.panel.hidden = true;
    this.panel.setAttribute("role", "dialog");
    this.panel.setAttribute("aria-label", "Support chat");

    const header = element("header", "header");
    this.title = element("span", "title");
    this.title.textContent = options.title ?? "Support";
    const close = element("button", "close");
    close.type = "button";
    close.setAttribute("aria-label", "Close chat");
    close.innerHTML = closeIcon;
    header.append(this.title, close);

    this.messages = element("div", "messages");
    this.messages.setAttribute("aria-live", "polite");

    this.form = element("form", "form");
    this.input = element("input", "input");
    this.input.type = "text";
    this.input.maxLength = 2000;
    this.input.placeholder = "Type your question...";
    this.input.setAttribute("aria-label", "Message");
    this.send = element("button", "send");
    this.send.type = "submit";
    this.send.textContent = "Send";
    this.form.append(this.input, this.send);

    this.panel.append(header, this.messages, this.form);
    root.append(style, launcher, this.panel);

    launcher.addEventListener("click", () => this.toggle());
    close.addEventListener("click", () => this.close());
    this.form.addEventListener("submit", (event) => {
      event.preventDefault();
      void this.ask(this.input.value);
    });

    if (options.greeting) {
      this.addMessage("assistant", options.greeting);
    }
  }

  mount(target: HTMLElement = document.body): void {
    target.append(this.host);
  }

  get isOpen(): boolean {
    return !this.panel.hidden;
  }

  open(): void {
    this.panel.hidden = false;
    this.input.focus();
    void this.loadConfig();
  }

  close(): void {
    this.panel.hidden = true;
  }

  toggle(): void {
    if (this.isOpen) {
      this.close();
    } else {
      this.open();
    }
  }

  async ask(text: string): Promise<void> {
    const message = text.trim();
    if (!message || this.abort) {
      return;
    }

    this.input.value = "";
    this.addMessage("user", message);
    const bubble = this.addMessage("assistant", "");
    bubble.classList.add("pending");
    this.setBusy(true);

    const abort = new AbortController();
    this.abort = abort;
    let sources: Source[] = [];
    let answer = "";

    try {
      const request = { conversationId: this.conversationId, visitorId: this.options.visitorId, message };
      for await (const event of this.options.api.chat(request, abort.signal)) {
        switch (event.type) {
          case "conversation":
            this.conversationId = event.conversationId;
            break;
          case "sources":
            sources = event.sources;
            break;
          case "delta":
            answer += event.text;
            bubble.classList.remove("pending");
            bubble.textContent = answer;
            this.scrollToEnd();
            break;
          case "done":
            this.renderSources(bubble, sources, answer);
            break;
          case "error":
            this.showError(bubble, event.error);
            break;
        }
      }
    } catch (error) {
      if (!abort.signal.aborted) {
        if (error instanceof WidgetApiError && error.status === 404) {
          this.conversationId = null;
        }
        this.showError(bubble, describe(error));
      }
    } finally {
      bubble.classList.remove("pending");
      this.abort = null;
      this.setBusy(false);
    }
  }

  destroy(): void {
    this.abort?.abort();
    this.host.remove();
  }

  private async loadConfig(): Promise<void> {
    if (this.configLoaded || this.options.title) {
      return;
    }

    this.configLoaded = true;
    try {
      const config = await this.options.api.getConfig();
      this.title.textContent = config.businessName;
    } catch {
      this.configLoaded = false;
    }
  }

  private addMessage(role: "user" | "assistant", text: string): HTMLElement {
    const bubble = element("div", `message ${role}`);
    bubble.textContent = text;
    this.messages.append(bubble);
    this.scrollToEnd();
    return bubble;
  }

  private renderSources(bubble: HTMLElement, sources: Source[], answer: string): void {
    const cited = sources.filter((source) => answer.includes(`[${source.number}]`));
    if (cited.length === 0) {
      return;
    }

    const list = element("div", "sources");
    list.textContent = "Sources: " + cited.map((source) => `[${source.number}] ${source.fileName}`).join(", ");
    bubble.append(list);
    this.scrollToEnd();
  }

  private showError(bubble: HTMLElement, text: string): void {
    bubble.className = "message error";
    bubble.textContent = text;
  }

  private setBusy(busy: boolean): void {
    this.send.disabled = busy;
    this.input.disabled = busy;
    if (!busy && this.isOpen) {
      this.input.focus();
    }
  }

  private scrollToEnd(): void {
    this.messages.scrollTop = this.messages.scrollHeight;
  }
}

function element<K extends keyof HTMLElementTagNameMap>(tag: K, className: string): HTMLElementTagNameMap[K] {
  const node = document.createElement(tag);
  node.className = className;
  return node;
}

function describe(error: unknown): string {
  if (error instanceof WidgetApiError) {
    if (error.status === 401 || error.status === 403) {
      return "This chat is not available on this website.";
    }
    if (error.status === 404) {
      return "The conversation has expired. Please ask again.";
    }
    if (error.status === 429) {
      return error.message || "Too many messages. Please wait a minute and try again.";
    }
  }
  return "Could not reach the assistant. Please try again later.";
}
