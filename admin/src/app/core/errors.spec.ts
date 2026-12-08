import { HttpErrorResponse } from '@angular/common/http';
import { describe, expect, it } from 'vitest';
import { errorMessage } from './errors';

describe('errorMessage', () => {
  it('uses the problem title', () => {
    const error = new HttpErrorResponse({
      status: 400,
      error: { title: 'File is larger than 10 MB.' },
    });

    expect(errorMessage(error)).toBe('File is larger than 10 MB.');
  });

  it('joins validation errors', () => {
    const error = new HttpErrorResponse({
      status: 400,
      error: {
        title: 'One or more validation errors occurred.',
        errors: { Email: ['Email is invalid.'], Password: ['Too short.'] },
      },
    });

    expect(errorMessage(error)).toBe('Email is invalid. Too short.');
  });

  it('explains when the server is down', () => {
    expect(errorMessage(new HttpErrorResponse({ status: 0 }))).toBe('The server is not reachable.');
  });

  it('falls back for unknown errors', () => {
    expect(errorMessage(new Error('boom'), 'Failed')).toBe('Failed');
  });
});
