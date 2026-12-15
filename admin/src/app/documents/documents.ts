import { DatePipe, DecimalPipe } from '@angular/common';
import { Component, DestroyRef, OnInit, computed, inject, signal } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { MatDialog } from '@angular/material/dialog';
import { MatIconModule } from '@angular/material/icon';
import { MatProgressBarModule } from '@angular/material/progress-bar';
import { MatTableModule } from '@angular/material/table';
import { MatTooltipModule } from '@angular/material/tooltip';
import { firstValueFrom } from 'rxjs';
import { DocumentItem, DocumentStatus, UsageSummary } from '../core/api.models';
import { ConfirmDialog, ConfirmDialogData } from '../shared/confirm-dialog';
import { Notifier } from '../shared/notifier';
import { SiteKeysService } from '../site-keys/site-keys.service';
import { UsageService } from '../usage/usage.service';
import { DocumentsService } from './documents.service';

export const ACCEPTED_FILES = '.txt,.md,.pdf,.docx';
export const POLL_INTERVAL_MS = 2000;

const STATUS_PILLS: Record<DocumentStatus, string> = {
  Ready: 'pill-green',
  Pending: 'pill-amber',
  Processing: 'pill-amber',
  Failed: 'pill-red',
};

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
  private readonly siteKeys = inject(SiteKeysService);
  private readonly usageService = inject(UsageService);
  private pollTimer: ReturnType<typeof setTimeout> | undefined;

  protected readonly accept = ACCEPTED_FILES;
  protected readonly columns = ['fileName', 'size', 'status', 'uploadedAt', 'actions'];
  protected readonly documents = signal<DocumentItem[]>([]);
  protected readonly loading = signal(true);
  protected readonly uploading = signal(false);
  protected readonly activeKeys = signal<number | null>(null);
  protected readonly usage = signal<UsageSummary | null>(null);
  protected readonly readyCount = computed(
    () => this.documents().filter((d) => d.status === 'Ready').length,
  );
  protected readonly inProgress = computed(() =>
    this.documents().some((d) => d.status === 'Pending' || d.status === 'Processing'),
  );

  constructor() {
    inject(DestroyRef).onDestroy(() => clearTimeout(this.pollTimer));
  }

  ngOnInit(): void {
    void this.load();
    void this.loadStats();
  }

  protected statusPill(status: DocumentStatus): string {
    return `pill status ${STATUS_PILLS[status]}`;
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

  private async loadStats(): Promise<void> {
    try {
      const [keys, usage] = await Promise.all([
        firstValueFrom(this.siteKeys.list()),
        firstValueFrom(this.usageService.summary(30)),
      ]);
      this.activeKeys.set(keys.filter((k) => k.isActive).length);
      this.usage.set(usage);
    } catch {
      this.activeKeys.set(null);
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
