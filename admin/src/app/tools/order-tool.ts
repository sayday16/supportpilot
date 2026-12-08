import { DatePipe } from '@angular/common';
import { Component, OnInit, inject, signal } from '@angular/core';
import { NonNullableFormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatDialog } from '@angular/material/dialog';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatIconModule } from '@angular/material/icon';
import { MatInputModule } from '@angular/material/input';
import { MatProgressBarModule } from '@angular/material/progress-bar';
import { MatSlideToggleModule } from '@angular/material/slide-toggle';
import { firstValueFrom } from 'rxjs';
import { OrderLookup, OrderStatusTool } from '../core/api.models';
import { ConfirmDialog, ConfirmDialogData } from '../shared/confirm-dialog';
import { Notifier } from '../shared/notifier';
import { describeLookup, toSaveRequest } from './order-tool-form';
import { OrderToolService } from './order-tool.service';

@Component({
  selector: 'app-order-tool',
  imports: [
    DatePipe,
    ReactiveFormsModule,
    MatButtonModule,
    MatCardModule,
    MatFormFieldModule,
    MatIconModule,
    MatInputModule,
    MatProgressBarModule,
    MatSlideToggleModule,
  ],
  templateUrl: './order-tool.html',
  styleUrl: './order-tool.css',
})
export class OrderTool implements OnInit {
  private readonly service = inject(OrderToolService);
  private readonly dialog = inject(MatDialog);
  private readonly notifier = inject(Notifier);
  private readonly formBuilder = inject(NonNullableFormBuilder);

  protected readonly tool = signal<OrderStatusTool | null>(null);
  protected readonly loading = signal(true);
  protected readonly saving = signal(false);
  protected readonly testing = signal(false);
  protected readonly lookup = signal<OrderLookup | null>(null);
  protected readonly describeLookup = describeLookup;
  protected readonly form = this.formBuilder.group({
    endpoint: ['', [Validators.required, Validators.maxLength(500)]],
    apiKey: ['', Validators.maxLength(500)],
    isEnabled: [true],
  });
  protected readonly testForm = this.formBuilder.group({
    orderNumber: ['', [Validators.required, Validators.pattern(/^[A-Za-z0-9][A-Za-z0-9-]{2,31}$/)]],
  });

  ngOnInit(): void {
    void this.load();
  }

  protected async save(clearApiKey = false): Promise<void> {
    if (this.form.invalid || this.saving()) {
      this.form.markAllAsTouched();
      return;
    }

    this.saving.set(true);
    try {
      const request = toSaveRequest(this.form.getRawValue(), clearApiKey);
      this.apply(await firstValueFrom(this.service.save(request)));
      this.notifier.info(clearApiKey ? 'API key removed' : 'Settings saved');
    } catch (error) {
      this.notifier.error(error);
    } finally {
      this.saving.set(false);
    }
  }

  protected async test(): Promise<void> {
    if (this.testForm.invalid || this.testing()) {
      this.testForm.markAllAsTouched();
      return;
    }

    this.testing.set(true);
    this.lookup.set(null);
    try {
      this.lookup.set(
        await firstValueFrom(this.service.test(this.testForm.getRawValue().orderNumber.trim())),
      );
    } catch (error) {
      this.notifier.error(error);
    } finally {
      this.testing.set(false);
    }
  }

  protected async remove(): Promise<void> {
    const data: ConfirmDialogData = {
      title: 'Remove order status tool?',
      message:
        'The assistant will stop checking order status. Saved URL and API key will be deleted.',
      action: 'Remove',
    };
    const confirmed = await firstValueFrom(this.dialog.open(ConfirmDialog, { data }).afterClosed());
    if (!confirmed) {
      return;
    }

    try {
      await firstValueFrom(this.service.remove());
      this.form.reset();
      this.lookup.set(null);
      this.apply(await firstValueFrom(this.service.get()));
      this.notifier.info('Order status tool removed');
    } catch (error) {
      this.notifier.error(error);
    }
  }

  private apply(tool: OrderStatusTool): void {
    this.tool.set(tool);
    this.form.patchValue({
      endpoint: tool.endpoint ?? '',
      apiKey: '',
      isEnabled: tool.isConfigured ? tool.isEnabled : true,
    });
  }

  private async load(): Promise<void> {
    try {
      this.apply(await firstValueFrom(this.service.get()));
    } catch (error) {
      this.notifier.error(error);
    } finally {
      this.loading.set(false);
    }
  }
}
