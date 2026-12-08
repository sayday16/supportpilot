import { describe, expect, it } from 'vitest';
import { buildScriptTag, parseOrigins } from './script-tag';

describe('buildScriptTag', () => {
  it('builds the embed tag with key and api url', () => {
    const tag = buildScriptTag('pk_abc', {
      widgetScriptUrl: 'https://cdn.example.com/widget.js',
      apiUrl: 'https://api.example.com/',
    });

    expect(tag).toBe(
      '<script src="https://cdn.example.com/widget.js" data-site-key="pk_abc" data-api-url="https://api.example.com" defer></script>',
    );
  });
});

describe('parseOrigins', () => {
  it('splits by lines, commas and spaces, trims slashes and removes duplicates', () => {
    expect(parseOrigins(' https://a.com/\nhttps://b.com, https://a.com\n\n')).toEqual([
      'https://a.com',
      'https://b.com',
    ]);
  });
});
