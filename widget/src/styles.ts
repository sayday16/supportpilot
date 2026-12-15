export const styles = `
:host {
  all: initial;
  --sp-accent: #22d3ee;
  --sp-accent-text: #062b33;
  --sp-user: #db2777;
  --sp-user-text: #ffffff;
  --sp-header: #1e293b;
  --sp-header-text: #f0abfc;
  --sp-border: #22304a;
  --sp-chip: #0e2f3a;
  --sp-chip-text: #67e8f9;
  --sp-bg: #131b2e;
  --sp-text: #e2e8f0;
  --sp-muted: #94a3b8;
  --sp-bubble: #1e293b;
  font-family: "Space Grotesk", Onest, system-ui, -apple-system, "Segoe UI", Roboto, sans-serif;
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
  border: 1px solid var(--sp-border);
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
  background: var(--sp-header);
  color: var(--sp-header-text);
  font-weight: 700;
}

.close {
  display: flex;
  align-items: center;
  justify-content: center;
  width: 32px;
  height: 32px;
  padding: 0;
  border: none;
  background: transparent;
  color: inherit;
  cursor: pointer;
}

.close svg {
  width: 18px;
  height: 18px;
}

.messages {
  flex: 1;
  overflow-y: auto;
  scrollbar-color: var(--sp-border) transparent;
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
  background: var(--sp-user);
  color: var(--sp-user-text);
  border-bottom-right-radius: 4px;
}

.message.assistant {
  align-self: flex-start;
  background: var(--sp-bubble);
  border-bottom-left-radius: 4px;
}

.message.error {
  align-self: flex-start;
  background: #4c0519;
  color: #fecdd3;
}

.message.pending::after {
  content: "...";
  color: var(--sp-muted);
}

.sources {
  margin-top: 6px;
  font-size: 12px;
  color: var(--sp-chip-text);
}

.form {
  display: flex;
  gap: 8px;
  padding: 12px;
  border-top: 1px solid var(--sp-border);
}

.input {
  flex: 1;
  min-width: 0;
  padding: 9px 12px;
  border: 1px solid var(--sp-border);
  border-radius: 10px;
  font: inherit;
  color: inherit;
  background: #0b1020;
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
  font-weight: 700;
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
