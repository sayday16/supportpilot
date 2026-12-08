import { DatePipe } from '@angular/common';
import { Component, effect, inject, input, signal } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { MatProgressBarModule } from '@angular/material/progress-bar';
import { RouterLink } from '@angular/router';
import { firstValueFrom } from 'rxjs';
import { ConversationMessage } from '../core/api.models';
import { Notifier } from '../shared/notifier';
import { ConversationsService } from './conversations.service';

@Component({
  selector: 'app-conversation-detail',
  imports: [DatePipe, RouterLink, MatButtonModule, MatIconModule, MatProgressBarModule],
  templateUrl: './conversation-detail.html',
  styleUrl: './conversation-detail.css',
})
export class ConversationDetail {
  private readonly service = inject(ConversationsService);
  private readonly notifier = inject(Notifier);

  readonly id = input.required<string>();
  protected readonly messages = signal<ConversationMessage[]>([]);
  protected readonly loading = signal(true);

  constructor() {
    effect(() => void this.load(this.id()));
  }

  private async load(id: string): Promise<void> {
    this.loading.set(true);
    try {
      this.messages.set(await firstValueFrom(this.service.messages(id)));
    } catch (error) {
      this.notifier.error(error);
    } finally {
      this.loading.set(false);
    }
  }
}
