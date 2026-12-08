import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { UsageSummary } from '../core/api.models';

@Injectable({ providedIn: 'root' })
export class UsageService {
  private readonly http = inject(HttpClient);

  summary(days: number): Observable<UsageSummary> {
    return this.http.get<UsageSummary>('/api/usage', { params: { days } });
  }
}
