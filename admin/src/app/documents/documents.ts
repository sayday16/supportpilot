import { DatePipe, DecimalPipe } from '@angular/common';
import { Component, DestroyRef, OnInit, computed, inject, signal } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { MatDialog } from '@angular/material/dialog';
import { MatIconModule } from '@angular/material/icon';
import { MatProgressBarModule } from '@angular/material/progress-bar';
import { MatTableModule } from '@angular/material/table';
import { MatTooltipModule } from '@angular/material/tooltip';
import { firstValueFrom } from 'rxjs';
import { DocumentItem } from '../core/api.models';
import { ConfirmDialog, ConfirmDialogData } from '../shared/confirm-dialog';
import { Notifier } from '../shared/notifier';
import { DocumentsService } from './documents.service';

export const ACCEPTED_FILES = '.txt,.md,.pdf,.docx';
export const POLL_INTERVAL_MS = 2000;

export interface DocumentStats {
  total: number;
  ready: number;
  inProgress: number;
  failed: number;
  totalKb: number;
}

export function documentStats(documents: DocumentItem[]): DocumentStats {
  return {
    total: documents.length,
    ready: documents.filter((d) => d.status === 'Ready').length,
    inProgress: documents.filter((d) => d.status === 'Pending' || d.status === 'Processing').length,
    failed: documents.filter((d) => d.status === 'Failed').length,
    totalKb: documents.reduce((sum, d) => sum + d.sizeBytes, 0) / 1024,
  };
}

@Component({
  selector: 'app-documents',
  imports: [
    DatePipe,
    DecimalPipe,
    MatTableModule,
    MatButtonModule,
    MatIconModule,
    MatProgressBarModule,
    MatTooltipModule,
  ],
  templateUrl: './documents.html',
  styleUrl: './documents.css',
})
export class Documents implements OnInit {
  private readonly service = inject(DocumentsService);
  private readonly dialog = inject(MatDialog);
  private readonly notifier = inject(Notifier);
  private pollTimer: ReturnType<typeof setTimeout> | undefined;

  protected readonly accept = ACCEPTED_FILES;
  protected readonly columns = ['fileName', 'size', 'status', 'uploadedAt', 'actions'];
  protected readonly documents = signal<DocumentItem[]>([]);
  protected readonly loading = signal(true);
  protected readonly uploading = signal(false);
  protected readonly inProgress = computed(() =>
    this.documents().some((d) => d.status === 'Pending' || d.status === 'Processing'),
  );
  protected readonly stats = computed(() => documentStats(this.documents()));

  constructor() {
    inject(DestroyRef).onDestroy(() => clearTimeout(this.pollTimer));
  }

  ngOnInit(): void {
    void this.load();
  }

  protected async upload(input: HTMLInputElement): Promise<void> {
    const files = Array.from(input.files ?? []);
    input.value = '';
    if (files.length === 0) {
      return;
    }

    this.uploading.set(true);
    for (const file of files) {
      try {
        await firstValueFrom(this.service.upload(file));
        this.notifier.info(`${file.name} uploaded`);
      } catch (error) {
        this.notifier.error(error);
      }
    }
    this.uploading.set(false);
    await this.load();
  }

  protected async remove(document: DocumentItem): Promise<void> {
    const data: ConfirmDialogData = {
      title: 'Delete document?',
      message: `${document.fileName} and its chunks will be removed. The assistant will stop using it.`,
      action: 'Delete',
    };
    const confirmed = await firstValueFrom(this.dialog.open(ConfirmDialog, { data }).afterClosed());
    if (!confirmed) {
      return;
    }

    try {
      await firstValueFrom(this.service.delete(document.id));
      this.documents.update((items) => items.filter((d) => d.id !== document.id));
      this.notifier.info(`${document.fileName} deleted`);
    } catch (error) {
      this.notifier.error(error);
    }
  }

  private async load(): Promise<void> {
    clearTimeout(this.pollTimer);
    try {
      this.documents.set(await firstValueFrom(this.service.list()));
    } catch (error) {
      this.notifier.error(error);
    } finally {
      this.loading.set(false);
    }

    if (this.inProgress()) {
      this.pollTimer = setTimeout(() => void this.load(), POLL_INTERVAL_MS);
    }
  }
}
