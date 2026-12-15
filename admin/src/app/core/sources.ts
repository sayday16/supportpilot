import { MessageSource } from './api.models';

export function citedSources(text: string, sources: MessageSource[]): MessageSource[] {
  return sources.filter((source) => text.includes(`[${source.number}]`));
}
