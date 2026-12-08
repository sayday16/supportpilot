import { DatePipe, DecimalPipe } from '@angular/common';
import { Component, OnInit, inject, signal } from '@angular/core';
import { MatIconModule } from '@angular/material/icon';
import { MatProgressBarModule } from '@angular/material/progress-bar';
import { MatTableModule } from '@angular/material/table';
import { Router } from '@angular/router';
import { firstValueFrom, forkJoin } from 'rxjs';
import { Conversation } from '../core/api.models';
import { Notifier } from '../shared/notifier';
import { SiteKeysService } from '../site-keys/site-keys.service';
import { ConversationsService } from './conversations.service';

export interface ConversationRow extends Conversation {
  source: string;
}

@Component({
  selector: 'app-conversations',
  imports: [DatePipe, DecimalPipe, MatTableModule, MatIconModule, MatProgressBarModule],
  templateUrl: './conversations.html',
  styleUrl: './conversations.css',
})
export class Conversations implements OnInit {
  private readonly conversations = inject(ConversationsService);
  private readonly siteKeys = inject(SiteKeysService);
  private readonly notifier = inject(Notifier);
  private readonly router = inject(Router);

  protected readonly columns = ['title', 'source', 'tokens', 'updatedAt'];
  protected readonly rows = signal<ConversationRow[]>([]);
  protected readonly loading = signal(true);

  async ngOnInit(): Promise<void> {
    try {
      const { conversations, siteKeys } = await firstValueFrom(
        forkJoin({ conversations: this.conversations.list(), siteKeys: this.siteKeys.list() }),
      );
      const names = new Map(siteKeys.map((key) => [key.id, key.name]));
      this.rows.set(
        conversations.map((conversation) => ({
          ...conversation,
          source: conversation.siteKeyId
            ? `Widget · ${names.get(conversation.siteKeyId) ?? 'unknown key'}`
            : 'Test chat',
        })),
      );
    } catch (error) {
      this.notifier.error(error);
    } finally {
      this.loading.set(false);
    }
  }

  protected open(row: ConversationRow): void {
    void this.router.navigate(['/conversations', row.id]);
  }
}
