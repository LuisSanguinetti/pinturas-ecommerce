import { Component, OnInit, inject, signal } from '@angular/core';
import { DatePipe } from '@angular/common';
import { AuditService } from '../../core/services/audit.service';
import { NotificationService } from '../../core/services/notification.service';
import { AuditLog } from '../../core/models/audit.models';

@Component({
  selector: 'app-audit-log',
  imports: [DatePipe],
  templateUrl: './audit-log.component.html',
})
export class AuditLogComponent implements OnInit {
  private readonly service = inject(AuditService);
  private readonly notify = inject(NotificationService);

  readonly entries = signal<AuditLog[]>([]);
  readonly loading = signal(false);
  readonly page = signal(1);
  readonly pageSize = 25;
  readonly total = signal(0);

  ngOnInit(): void {
    this.load();
  }

  load(): void {
    this.loading.set(true);
    this.service.list(this.page(), this.pageSize).subscribe({
      next: (res) => {
        this.entries.set(res.items);
        this.total.set(res.total);
        this.loading.set(false);
      },
      error: () => {
        this.notify.error('No se pudo cargar el registro de actividad.');
        this.loading.set(false);
      },
    });
  }

  get totalPages(): number {
    return Math.max(1, Math.ceil(this.total() / this.pageSize));
  }

  changePage(delta: number): void {
    const next = this.page() + delta;
    if (next >= 1 && next <= this.totalPages) {
      this.page.set(next);
      this.load();
    }
  }
}
