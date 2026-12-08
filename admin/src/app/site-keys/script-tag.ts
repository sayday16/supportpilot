export interface ScriptTagOptions {
  widgetScriptUrl: string;
  apiUrl: string;
}

export function buildScriptTag(publicKey: string, options: ScriptTagOptions): string {
  const apiUrl = options.apiUrl.replace(/\/+$/, '');
  return `<script src="${options.widgetScriptUrl}" data-site-key="${publicKey}" data-api-url="${apiUrl}" defer></script>`;
}

export function parseOrigins(text: string): string[] {
  return [
    ...new Set(
      text
        .split(/[\s,]+/)
        .map((origin) => origin.trim().replace(/\/+$/, ''))
        .filter((origin) => origin.length > 0),
    ),
  ];
}
