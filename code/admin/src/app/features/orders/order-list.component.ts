import { Component, OnInit, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { DatePipe, DecimalPipe } from '@angular/common';
import { OrderService } from '../../core/services/order.service';
import { NotificationService } from '../../core/services/notification.service';
import { Order, OrderStatus, ORDER_STATUS_LABELS } from '../../core/models/order.models';

@Component({
  selector: 'app-order-list',
  imports: [RouterLink, DatePipe, DecimalPipe],
  templateUrl: './order-list.component.html',
})
export class OrderListComponent implements OnInit {
  private readonly service = inject(OrderService);
  private readonly notify = inject(NotificationService);

  readonly orders = signal<Order[]>([]);
  readonly loading = signal(false);
  readonly page = signal(1);
  readonly pageSize = 20;
  readonly total = signal(0);
  statusFilter: OrderStatus | undefined;

  readonly labels = ORDER_STATUS_LABELS;
  // For the filter dropdown: [numericStatus, label] pairs.
  readonly statusOptions = Object.entries(ORDER_STATUS_LABELS).map(([value, label]) => ({
    value: Number(value) as OrderStatus,
    label,
  }));

  ngOnInit(): void {
    this.load();
  }

  onStatusChange(value: string): void {
    this.statusFilter = value === '' ? undefined : (Number(value) as OrderStatus);
    this.page.set(1);
    this.load();
  }

  load(): void {
    this.loading.set(true);
    this.service.list(this.page(), this.pageSize, this.statusFilter).subscribe({
      next: (res) => {
        this.orders.set(res.items);
        this.total.set(res.total);
        this.loading.set(false);
      },
      error: () => {
        this.notify.error('No se pudieron cargar los pedidos.');
        this.loading.set(false);
      },
    });
  }

  statusLabel(status: OrderStatus): string {
    return this.labels[status];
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
