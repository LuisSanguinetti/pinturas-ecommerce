import { Component, inject, signal } from '@angular/core';
import { ImportService } from '../../core/services/import.service';
import { NotificationService } from '../../core/services/notification.service';
import { ImportResult } from '../../core/models/promotion.models';

@Component({
  selector: 'app-import',
  imports: [],
  templateUrl: './import.component.html',
})
export class ImportComponent {
  private readonly service = inject(ImportService);
  private readonly notify = inject(NotificationService);

  readonly file = signal<File | null>(null);
  readonly result = signal<ImportResult | null>(null);
  readonly error = signal<string | null>(null);
  readonly busy = signal(false);

  onFile(event: Event): void {
    const input = event.target as HTMLInputElement;
    this.file.set(input.files?.[0] ?? null);
    this.result.set(null);
  }

  run(dryRun: boolean): void {
    const file = this.file();
    if (!file) {
      this.error.set('Choose a CSV file first.');
      return;
    }
    this.busy.set(true);
    this.error.set(null);
    this.service.importProducts(file, 'csv', dryRun).subscribe({
      next: (res) => {
        this.result.set(res);
        this.busy.set(false);
        this.notify.success(
          dryRun
            ? `Dry run: ${res.inserted} new, ${res.updated} updated (nothing saved).`
            : `Import committed: ${res.inserted} new, ${res.updated} updated.`,
        );
      },
      error: (err) => {
        this.error.set(err?.error?.detail ?? 'Import failed.');
        this.busy.set(false);
        this.notify.error(err?.error?.detail ?? 'Import failed.');
      },
    });
  }

  actionLabel(action: ImportResult['outcomes'][number]['action']): string {
    return typeof action === 'number' ? ['Insert', 'Update', 'Unchanged'][action] ?? String(action) : action;
  }
}
