import { HttpClient, HttpContext, HttpContextToken } from '@angular/common/http';
import { Injectable, computed, inject, signal } from '@angular/core';
import { Router } from '@angular/router';
import { firstValueFrom } from 'rxjs';
import { AuthTokens, CurrentUser } from './api.models';

export const SKIP_AUTH = new HttpContextToken<boolean>(() => false);

export const REFRESH_TOKEN_KEY = 'supportpilot.refreshToken';

@Injectable({ providedIn: 'root' })
export class AuthService {
  private readonly http = inject(HttpClient);
  private readonly router = inject(Router);
  private readonly accessToken = signal<string | null>(null);
  private refreshing: Promise<boolean> | null = null;

  readonly user = signal<CurrentUser | null>(null);
  readonly isAuthenticated = computed(() => this.accessToken() !== null);

  token(): string | null {
    return this.accessToken();
  }

  async login(email: string, password: string): Promise<void> {
    const tokens = await firstValueFrom(
      this.http.post<AuthTokens>('/api/auth/login', { email, password }, { context: skipAuth() }),
    );
    await this.start(tokens);
  }

  async register(tenantName: string, email: string, password: string): Promise<void> {
    await firstValueFrom(
      this.http.post(
        '/api/auth/register',
        { tenantName, email, password },
        { context: skipAuth() },
      ),
    );
    await this.login(email, password);
  }

  async restoreSession(): Promise<boolean> {
    return this.isAuthenticated() || this.refresh();
  }

  refresh(): Promise<boolean> {
    this.refreshing ??= this.refreshTokens().finally(() => (this.refreshing = null));
    return this.refreshing;
  }

  async logout(): Promise<void> {
    const refreshToken = localStorage.getItem(REFRESH_TOKEN_KEY);
    this.clear();
    if (refreshToken) {
      await firstValueFrom(
        this.http.post('/api/auth/logout', { refreshToken }, { context: skipAuth() }),
      ).catch(() => undefined);
    }
    await this.router.navigate(['/login']);
  }

  async expire(): Promise<void> {
    this.clear();
    await this.router.navigate(['/login'], { queryParams: { returnUrl: this.router.url } });
  }

  private async refreshTokens(): Promise<boolean> {
    const refreshToken = localStorage.getItem(REFRESH_TOKEN_KEY);
    if (!refreshToken) {
      return false;
    }

    try {
      const tokens = await firstValueFrom(
        this.http.post<AuthTokens>('/api/auth/refresh', { refreshToken }, { context: skipAuth() }),
      );
      await this.start(tokens);
      return true;
    } catch {
      this.clear();
      return false;
    }
  }

  private async start(tokens: AuthTokens): Promise<void> {
    this.accessToken.set(tokens.accessToken);
    localStorage.setItem(REFRESH_TOKEN_KEY, tokens.refreshToken);
    this.user.set(await firstValueFrom(this.http.get<CurrentUser>('/api/auth/me')));
  }

  private clear(): void {
    this.accessToken.set(null);
    this.user.set(null);
    localStorage.removeItem(REFRESH_TOKEN_KEY);
  }
}

function skipAuth(): HttpContext {
  return new HttpContext().set(SKIP_AUTH, true);
}
