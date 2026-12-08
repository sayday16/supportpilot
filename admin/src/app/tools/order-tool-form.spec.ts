import { describe, expect, it } from 'vitest';
import { describeLookup, toSaveRequest } from './order-tool-form';

describe('toSaveRequest', () => {
  const value = { endpoint: ' https://shop.example.com/orders ', apiKey: '', isEnabled: true };

  it('keeps the stored key when the field is empty', () => {
    expect(toSaveRequest(value, false)).toEqual({
      endpoint: 'https://shop.example.com/orders',
      apiKey: null,
      isEnabled: true,
    });
  });

  it('sends a new key trimmed', () => {
    expect(toSaveRequest({ ...value, apiKey: ' secret ' }, false).apiKey).toBe('secret');
  });

  it('sends an empty key to clear it', () => {
    expect(toSaveRequest({ ...value, apiKey: 'secret' }, true).apiKey).toBe('');
  });
});

describe('describeLookup', () => {
  it('adds the http status when present', () => {
    expect(describeLookup({ status: 'Failed', httpStatusCode: 401, order: null })).toBe(
      'Request failed (HTTP 401)',
    );
    expect(describeLookup({ status: 'TimedOut', httpStatusCode: null, order: null })).toBe(
      'Request timed out',
    );
  });
});
