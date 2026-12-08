import { WidgetApi } from "./api";
import { getVisitorId } from "./visitor";
import { ChatWidget } from "./widget";

declare global {
  interface Window {
    SupportPilot?: ChatWidget;
  }
}

function findScript(): HTMLScriptElement | null {
  const current = document.currentScript;
  if (current instanceof HTMLScriptElement && current.dataset.siteKey) {
    return current;
  }
  return document.querySelector<HTMLScriptElement>("script[data-site-key]");
}

function resolveApiUrl(script: HTMLScriptElement): string | null {
  if (script.dataset.apiUrl) {
    return script.dataset.apiUrl;
  }
  return script.src ? new URL(script.src).origin : null;
}

function start(): void {
  if (window.SupportPilot) {
    return;
  }

  const script = findScript();
  const siteKey = script?.dataset.siteKey;
  const apiUrl = script ? resolveApiUrl(script) : null;
  if (!script || !siteKey || !apiUrl) {
    console.error("SupportPilot: add data-site-key and data-api-url to the widget script tag.");
    return;
  }

  const widget = new ChatWidget({
    api: new WidgetApi(apiUrl, siteKey),
    visitorId: getVisitorId(),
    title: script.dataset.title,
    greeting: script.dataset.greeting ?? "Hi! Ask me anything about our products, delivery or returns.",
  });
  widget.mount();
  window.SupportPilot = widget;
}

if (document.readyState === "loading") {
  document.addEventListener("DOMContentLoaded", start, { once: true });
} else {
  start();
}
