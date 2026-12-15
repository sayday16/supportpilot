import { Component, DestroyRef, ElementRef, inject, signal, viewChild } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatIconModule } from '@angular/material/icon';
import { MatInputModule } from '@angular/material/input';
import { MessageSource } from '../core/api.models';
import { citedSources } from '../core/sources';
import { ChatApi } from './chat-api';

export interface ChatLine {
  role: 'user' | 'assistant';
  text: string;
  sources: MessageSource[];
  tools?: string[];
  error?: string;
  tokens?: number;
}

@Component({
  selector: 'app-test-chat',
  imports: [FormsModule, MatButtonModule, MatFormFieldModule, MatIconModule, MatInputModule],
  templateUrl: './test-chat.html',
  styleUrl: './test-chat.css',
})
export class TestChat {
  private readonly api = inject(ChatApi);
  private readonly log = viewChild<ElementRef<HTMLElement>>('log');
  private abort: AbortController | null = null;

  protected readonly lines = signal<ChatLine[]>([]);
  protected readonly streaming = signal(false);
  protected readonly conversationId = signal<string | null>(null);
  protected draft = '';
  protected readonly citedSources = citedSources;

  constructor() {
    inject(DestroyRef).onDestroy(() => this.abort?.abort());
  }

  protected newConversation(): void {
    this.abort?.abort();
    this.lines.set([]);
    this.conversationId.set(null);
  }

  protected stop(): void {
    this.abort?.abort();
  }

  async send(): Promise<void> {
    const message = this.draft.trim();
    if (!message || this.streaming()) {
      return;
    }

    this.draft = '';
    this.lines.update((lines) => [
      ...lines,
      { role: 'user', text: message, sources: [] },
      { role: 'assistant', text: '', sources: [] },
    ]);
    this.streaming.set(true);
    this.abort = new AbortController();

    try {
      for await (const event of this.api.send(message, this.conversationId(), this.abort.signal)) {
        switch (event.type) {
          case 'conversation':
            this.conversationId.set(event.conversationId);
            break;
          case 'sources':
            this.updateAnswer((line) => ({ ...line, sources: event.sources }));
            break;
          case 'tool':
            this.updateAnswer((line) => ({ ...line, tools: [...(line.tools ?? []), event.name] }));
            break;
          case 'delta':
            this.updateAnswer((line) => ({ ...line, text: line.text + event.text }));
            break;
          case 'done':
            this.updateAnswer((line) => ({
              ...line,
              tokens: event.inputTokens + event.outputTokens,
            }));
            break;
          case 'error':
            this.updateAnswer((line) => ({ ...line, error: event.error }));
            break;
        }
        this.scrollToEnd();
      }
    } catch (error) {
      if (!(error instanceof DOMException && error.name === 'AbortError')) {
        const text = error instanceof Error ? error.message : 'The assistant failed to answer.';
        this.updateAnswer((line) => ({ ...line, error: text }));
      }
    } finally {
      this.streaming.set(false);
      this.abort = null;
    }
  }

  private updateAnswer(change: (line: ChatLine) => ChatLine): void {
    this.lines.update((lines) => [...lines.slice(0, -1), change(lines[lines.length - 1])]);
  }

  private scrollToEnd(): void {
    const element = this.log()?.nativeElement;
    if (element) {
      element.scrollTop = element.scrollHeight;
    }
  }
}
