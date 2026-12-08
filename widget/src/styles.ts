export const styles = `
:host {
  all: initial;
  --sp-accent: #2563eb;
  --sp-accent-text: #ffffff;
  --sp-bg: #ffffff;
  --sp-text: #111827;
  --sp-muted: #6b7280;
  --sp-bubble: #f3f4f6;
  font-family: system-ui, -apple-system, "Segoe UI", Roboto, sans-serif;
  font-size: 14px;
  line-height: 1.45;
  color: var(--sp-text);
}

* {
  box-sizing: border-box;
}

.launcher {
  position: fixed;
  right: 20px;
  bottom: 20px;
  z-index: 2147483000;
  width: 56px;
  height: 56px;
  border: none;
  border-radius: 50%;
  background: var(--sp-accent);
  color: var(--sp-accent-text);
  cursor: pointer;
  box-shadow: 0 6px 20px rgba(0, 0, 0, 0.2);
  display: flex;
  align-items: center;
  justify-content: center;
}

.launcher svg {
  width: 26px;
  height: 26px;
}

.panel {
  position: fixed;
  right: 20px;
  bottom: 88px;
  z-index: 2147483000;
  width: 370px;
  height: min(560px, calc(100vh - 110px));
  display: flex;
  flex-direction: column;
  background: var(--sp-bg);
  border-radius: 14px;
  box-shadow: 0 12px 40px rgba(0, 0, 0, 0.22);
  overflow: hidden;
}

.panel[hidden] {
  display: none;
}

.header {
  display: flex;
  align-items: center;
  justify-content: space-between;
  padding: 14px 16px;
  background: var(--sp-accent);
  color: var(--sp-accent-text);
  font-weight: 600;
}

.close {
  border: none;
  background: transparent;
  color: inherit;
  font-size: 22px;
  line-height: 1;
  cursor: pointer;
}

.messages {
  flex: 1;
  overflow-y: auto;
  padding: 16px;
  display: flex;
  flex-direction: column;
  gap: 10px;
}

.message {
  max-width: 85%;
  padding: 9px 12px;
  border-radius: 12px;
  white-space: pre-wrap;
  word-wrap: break-word;
}

.message.user {
  align-self: flex-end;
  background: var(--sp-accent);
  color: var(--sp-accent-text);
}

.message.assistant {
  align-self: flex-start;
  background: var(--sp-bubble);
}

.message.error {
  align-self: flex-start;
  background: #fef2f2;
  color: #b91c1c;
}

.message.pending::after {
  content: "...";
  color: var(--sp-muted);
}

.sources {
  margin-top: 6px;
  font-size: 12px;
  color: var(--sp-muted);
}

.form {
  display: flex;
  gap: 8px;
  padding: 12px;
  border-top: 1px solid #e5e7eb;
}

.input {
  flex: 1;
  min-width: 0;
  padding: 9px 12px;
  border: 1px solid #d1d5db;
  border-radius: 10px;
  font: inherit;
  color: inherit;
  background: #ffffff;
}

.input:focus {
  outline: 2px solid var(--sp-accent);
  outline-offset: -1px;
}

.send {
  padding: 0 14px;
  border: none;
  border-radius: 10px;
  background: var(--sp-accent);
  color: var(--sp-accent-text);
  font: inherit;
  font-weight: 600;
  cursor: pointer;
}

.send:disabled {
  opacity: 0.5;
  cursor: default;
}

@media (max-width: 480px) {
  .panel {
    right: 0;
    bottom: 0;
    width: 100vw;
    height: 100%;
    border-radius: 0;
  }
}
`;
