import { DatePipe } from '@angular/common';
import { Component, effect, inject, input, signal } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { MatProgressBarModule } from '@angular/material/progress-bar';
import { RouterLink } from '@angular/router';
import { firstValueFrom, forkJoin } from 'rxjs';
import { ConversationMessage, ToolCall } from '../core/api.models';
import { describeStatus } from '../tools/order-tool-form';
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
  protected readonly toolCalls = signal<ToolCall[]>([]);
  protected readonly describeStatus = describeStatus;
  protected readonly loading = signal(true);

  constructor() {
    effect(() => void this.load(this.id()));
  }

  private async load(id: string): Promise<void> {
    this.loading.set(true);
    try {
      const { messages, toolCalls } = await firstValueFrom(
        forkJoin({ messages: this.service.messages(id), toolCalls: this.service.toolCalls(id) }),
      );
      this.messages.set(messages);
      this.toolCalls.set(toolCalls);
    } catch (error) {
      this.notifier.error(error);
    } finally {
      this.loading.set(false);
    }
  }
}
