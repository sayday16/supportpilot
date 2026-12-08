import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { Conversation, ConversationMessage, ToolCall } from '../core/api.models';

@Injectable({ providedIn: 'root' })
export class ConversationsService {
  private readonly http = inject(HttpClient);

  list(): Observable<Conversation[]> {
    return this.http.get<Conversation[]>('/api/conversations');
  }

  messages(id: string): Observable<ConversationMessage[]> {
    return this.http.get<ConversationMessage[]>(`/api/conversations/${id}/messages`);
  }

  toolCalls(id: string): Observable<ToolCall[]> {
    return this.http.get<ToolCall[]>(`/api/conversations/${id}/tool-calls`);
  }
}
