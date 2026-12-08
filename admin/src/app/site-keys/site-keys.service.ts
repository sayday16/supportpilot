import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { SiteKey } from '../core/api.models';

@Injectable({ providedIn: 'root' })
export class SiteKeysService {
  private readonly http = inject(HttpClient);

  list(): Observable<SiteKey[]> {
    return this.http.get<SiteKey[]>('/api/site-keys');
  }

  create(name: string, allowedOrigins: string[]): Observable<SiteKey> {
    return this.http.post<SiteKey>('/api/site-keys', { name, allowedOrigins });
  }

  updateOrigins(id: string, allowedOrigins: string[]): Observable<SiteKey> {
    return this.http.put<SiteKey>(`/api/site-keys/${id}/origins`, { allowedOrigins });
  }

  revoke(id: string): Observable<SiteKey> {
    return this.http.post<SiteKey>(`/api/site-keys/${id}/revoke`, {});
  }
}
