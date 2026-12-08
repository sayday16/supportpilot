const storageKey = "supportpilot:visitor";

export function getVisitorId(storage: Storage | null = safeLocalStorage()): string {
  const existing = storage?.getItem(storageKey);
  if (existing && /^[A-Za-z0-9_-]{8,64}$/.test(existing)) {
    return existing;
  }

  const visitorId = crypto.randomUUID();
  storage?.setItem(storageKey, visitorId);
  return visitorId;
}

function safeLocalStorage(): Storage | null {
  try {
    return window.localStorage;
  } catch {
    return null;
  }
}
