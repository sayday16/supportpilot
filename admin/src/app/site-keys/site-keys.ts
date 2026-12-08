import { Clipboard } from '@angular/cdk/clipboard';
import { DatePipe } from '@angular/common';
import { Component, OnInit, inject, signal } from '@angular/core';
import {
  FormGroupDirective,
  NonNullableFormBuilder,
  ReactiveFormsModule,
  Validators,
} from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatDialog } from '@angular/material/dialog';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatIconModule } from '@angular/material/icon';
import { MatInputModule } from '@angular/material/input';
import { MatProgressBarModule } from '@angular/material/progress-bar';
import { firstValueFrom } from 'rxjs';
import { appSettings } from '../app-settings';
import { SiteKey } from '../core/api.models';
import { ConfirmDialog, ConfirmDialogData } from '../shared/confirm-dialog';
import { Notifier } from '../shared/notifier';
import { buildScriptTag, parseOrigins } from './script-tag';
import { SiteKeysService } from './site-keys.service';

@Component({
  selector: 'app-site-keys',
  imports: [
    DatePipe,
    ReactiveFormsModule,
    MatCardModule,
    MatButtonModule,
    MatIconModule,
    MatFormFieldModule,
    MatInputModule,
    MatProgressBarModule,
  ],
  templateUrl: './site-keys.html',
  styleUrl: './site-keys.css',
})
export class SiteKeys implements OnInit {
  private readonly service = inject(SiteKeysService);
  private readonly dialog = inject(MatDialog);
  private readonly notifier = inject(Notifier);
  private readonly clipboard = inject(Clipboard);
  private readonly formBuilder = inject(NonNullableFormBuilder);

  protected readonly siteKeys = signal<SiteKey[]>([]);
  protected readonly loading = signal(true);
  protected readonly creating = signal(false);
  protected readonly editing = signal<string | null>(null);
  protected readonly createForm = this.formBuilder.group({
    name: ['', [Validators.required, Validators.maxLength(100)]],
    origins: ['', Validators.required],
  });
  protected readonly originsControl = this.formBuilder.control('');

  ngOnInit(): void {
    void this.load();
  }

  protected scriptTag(siteKey: SiteKey): string {
    return buildScriptTag(siteKey.publicKey, {
      widgetScriptUrl: appSettings.widgetScriptUrl,
      apiUrl: appSettings.publicApiUrl,
    });
  }

  protected copy(text: string, what: string): void {
    if (this.clipboard.copy(text)) {
      this.notifier.info(`${what} copied`);
    }
  }

  protected async create(formDirective: FormGroupDirective): Promise<void> {
    if (this.createForm.invalid || this.creating()) {
      this.createForm.markAllAsTouched();
      return;
    }

    this.creating.set(true);
    try {
      const { name, origins } = this.createForm.getRawValue();
      const siteKey = await firstValueFrom(this.service.create(name.trim(), parseOrigins(origins)));
      this.siteKeys.update((items) => [siteKey, ...items]);
      formDirective.resetForm();
      this.notifier.info('Site key created');
    } catch (error) {
      this.notifier.error(error);
    } finally {
      this.creating.set(false);
    }
  }

  protected startEditing(siteKey: SiteKey): void {
    this.originsControl.setValue(siteKey.allowedOrigins.join('\n'));
    this.editing.set(siteKey.id);
  }

  protected async saveOrigins(siteKey: SiteKey): Promise<void> {
    try {
      const updated = await firstValueFrom(
        this.service.updateOrigins(siteKey.id, parseOrigins(this.originsControl.value)),
      );
      this.replace(updated);
      this.editing.set(null);
      this.notifier.info('Allowed origins saved');
    } catch (error) {
      this.notifier.error(error);
    }
  }

  protected async revoke(siteKey: SiteKey): Promise<void> {
    const data: ConfirmDialogData = {
      title: 'Revoke site key?',
      message: `The widget on sites that use "${siteKey.name}" will stop working immediately. This cannot be undone.`,
      action: 'Revoke',
    };
    const confirmed = await firstValueFrom(this.dialog.open(ConfirmDialog, { data }).afterClosed());
    if (!confirmed) {
      return;
    }

    try {
      this.replace(await firstValueFrom(this.service.revoke(siteKey.id)));
      this.notifier.info('Site key revoked');
    } catch (error) {
      this.notifier.error(error);
    }
  }

  private replace(siteKey: SiteKey): void {
    this.siteKeys.update((items) => items.map((item) => (item.id === siteKey.id ? siteKey : item)));
  }

  private async load(): Promise<void> {
    try {
      this.siteKeys.set(await firstValueFrom(this.service.list()));
    } catch (error) {
      this.notifier.error(error);
    } finally {
      this.loading.set(false);
    }
  }
}
