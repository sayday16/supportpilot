import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { DocumentItem } from '../core/api.models';

@Injectable({ providedIn: 'root' })
export class DocumentsService {
  private readonly http = inject(HttpClient);

  list(): Observable<DocumentItem[]> {
    return this.http.get<DocumentItem[]>('/api/documents');
  }

  upload(file: File): Observable<DocumentItem> {
    const body = new FormData();
    body.append('file', file, file.name);
    return this.http.post<DocumentItem>('/api/documents', body);
  }

  delete(id: string): Observable<void> {
    return this.http.delete<void>(`/api/documents/${id}`);
  }
}
