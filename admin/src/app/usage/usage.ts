import { CurrencyPipe, DatePipe, DecimalPipe } from '@angular/common';
import { Component, computed, effect, inject, signal } from '@angular/core';
import { MatButtonToggleModule } from '@angular/material/button-toggle';
import { MatCardModule } from '@angular/material/card';
import { MatProgressBarModule } from '@angular/material/progress-bar';
import { MatTableModule } from '@angular/material/table';
import { firstValueFrom } from 'rxjs';
import { UsageSummary } from '../core/api.models';
import { Notifier } from '../shared/notifier';
import { UsageService } from './usage.service';

@Component({
  selector: 'app-usage',
  imports: [
    CurrencyPipe,
    DatePipe,
    DecimalPipe,
    MatButtonToggleModule,
    MatCardModule,
    MatProgressBarModule,
    MatTableModule,
  ],
  templateUrl: './usage.html',
  styleUrl: './usage.css',
})
export class Usage {
  private readonly service = inject(UsageService);
  private readonly notifier = inject(Notifier);

  protected readonly periods = [7, 30, 90];
  protected readonly columns = ['date', 'questions', 'inputTokens', 'outputTokens', 'cost'];
  protected readonly days = signal(30);
  protected readonly summary = signal<UsageSummary | null>(null);
  protected readonly loading = signal(true);
  protected readonly monthPercent = computed(() => {
    const month = this.summary()?.month;
    if (!month || month.limit <= 0) {
      return 100;
    }
    return Math.min(100, (month.used / month.limit) * 100);
  });
  protected readonly activeDays = computed(() =>
    (this.summary()?.days ?? [])
      .filter((day) => day.questions > 0 || day.inputTokens > 0)
      .reverse(),
  );

  constructor() {
    effect(() => void this.load(this.days()));
  }

  private async load(days: number): Promise<void> {
    this.loading.set(true);
    try {
      this.summary.set(await firstValueFrom(this.service.summary(days)));
    } catch (error) {
      this.notifier.error(error);
    } finally {
      this.loading.set(false);
    }
  }
}
