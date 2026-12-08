import { HttpClient, provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { Router, provideRouter } from '@angular/router';
import { firstValueFrom } from 'rxjs';
import { afterEach, beforeEach, describe, expect, it } from 'vitest';
import { AuthTokens } from './api.models';
import { authInterceptor } from './auth.interceptor';
import { AuthService, REFRESH_TOKEN_KEY } from './auth.service';

const tokens = (access: string, refresh: string): AuthTokens => ({
  accessToken: access,
  accessTokenExpiresAt: '',
  refreshToken: refresh,
  refreshTokenExpiresAt: '',
});

const user = { userId: 'u1', tenantId: 't1', email: 'owner@example.com', role: 'Owner' };

describe('authInterceptor', () => {
  let http: HttpClient;
  let backend: HttpTestingController;
  let auth: AuthService;

  beforeEach(() => {
    localStorage.clear();
    TestBed.configureTestingModule({
      providers: [
        provideRouter([{ path: 'login', children: [] }]),
        provideHttpClient(withInterceptors([authInterceptor])),
        provideHttpClientTesting(),
      ],
    });
    http = TestBed.inject(HttpClient);
    backend = TestBed.inject(HttpTestingController);
    auth = TestBed.inject(AuthService);
  });

  afterEach(() => backend.verify());

  async function signIn(): Promise<void> {
    const login = auth.login('owner@example.com', 'Passw0rd!');
    const loginRequest = backend.expectOne('/api/auth/login');
    expect(loginRequest.request.headers.has('Authorization')).toBe(false);
    loginRequest.flush(tokens('access-1', 'refresh-1'));
    await Promise.resolve();
    backend.expectOne('/api/auth/me').flush(user);
    await login;
  }

  it('adds the bearer token and keeps the refresh token', async () => {
    await signIn();

    const result = firstValueFrom(http.get('/api/documents'));
    const request = backend.expectOne('/api/documents');
    expect(request.request.headers.get('Authorization')).toBe('Bearer access-1');
    request.flush([]);

    await result;
    expect(localStorage.getItem(REFRESH_TOKEN_KEY)).toBe('refresh-1');
    expect(auth.user()?.email).toBe('owner@example.com');
  });

  it('refreshes once on 401 and retries the request', async () => {
    await signIn();

    const result = firstValueFrom(http.get<string[]>('/api/documents'));
    backend.expectOne('/api/documents').flush(null, { status: 401, statusText: 'Unauthorized' });

    const refresh = backend.expectOne('/api/auth/refresh');
    expect(refresh.request.body).toEqual({ refreshToken: 'refresh-1' });
    refresh.flush(tokens('access-2', 'refresh-2'));
    await Promise.resolve();
    backend.expectOne('/api/auth/me').flush(user);
    await new Promise((resolve) => setTimeout(resolve));

    const retry = backend.expectOne('/api/documents');
    expect(retry.request.headers.get('Authorization')).toBe('Bearer access-2');
    retry.flush(['ok']);

    expect(await result).toEqual(['ok']);
    expect(localStorage.getItem(REFRESH_TOKEN_KEY)).toBe('refresh-2');
  });

  it('signs out when refresh fails', async () => {
    await signIn();

    const result = firstValueFrom(http.get('/api/documents'));
    backend.expectOne('/api/documents').flush(null, { status: 401, statusText: 'Unauthorized' });
    backend.expectOne('/api/auth/refresh').flush(null, { status: 401, statusText: 'Unauthorized' });

    await expect(result).rejects.toMatchObject({ status: 401 });
    await new Promise((resolve) => setTimeout(resolve));
    expect(auth.isAuthenticated()).toBe(false);
    expect(TestBed.inject(Router).url).toMatch(/^\/login/);
    expect(localStorage.getItem(REFRESH_TOKEN_KEY)).toBeNull();
  });

  it('restores the session from a stored refresh token', async () => {
    localStorage.setItem(REFRESH_TOKEN_KEY, 'stored');

    const restored = auth.restoreSession();
    backend.expectOne('/api/auth/refresh').flush(tokens('access-3', 'refresh-3'));
    await Promise.resolve();
    backend.expectOne('/api/auth/me').flush(user);

    expect(await restored).toBe(true);
    expect(auth.token()).toBe('access-3');
  });

  it('does not restore without a refresh token', async () => {
    expect(await auth.restoreSession()).toBe(false);
  });
});
