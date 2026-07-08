import { Component, OnInit, inject, signal } from '@angular/core';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { DatePipe, DecimalPipe } from '@angular/common';
import { OrderService } from '../../core/services/order.service';
import { NotificationService } from '../../core/services/notification.service';
import {
  DeliveryMethod,
  DELIVERY_METHOD_LABELS,
  Order,
  OrderItem,
  OrderStatus,
  ORDER_STATUS_LABELS,
} from '../../core/models/order.models';

@Component({
  selector: 'app-order-detail',
  imports: [RouterLink, DatePipe, DecimalPipe],
  templateUrl: './order-detail.component.html',
})
export class OrderDetailComponent implements OnInit {
  private readonly route = inject(ActivatedRoute);
  private readonly service = inject(OrderService);
  private readonly notify = inject(NotificationService);

  readonly order = signal<Order | null>(null);
  readonly items = signal<OrderItem[]>([]);
  readonly error = signal<string | null>(null);
  readonly busy = signal(false);

  readonly labels = ORDER_STATUS_LABELS;
  readonly OrderStatus = OrderStatus;
  // Statuses an admin can transition to (the service validates legality).
  readonly transitions: OrderStatus[] = [
    OrderStatus.Processing,
    OrderStatus.Shipped,
    OrderStatus.Delivered,
    OrderStatus.Cancelled,
    OrderStatus.Refunded,
  ];

  ngOnInit(): void {
    const id = this.route.snapshot.paramMap.get('id')!;
    this.reload(id);
  }

  private reload(id: string): void {
    this.service.get(id).subscribe({
      next: (o) => this.order.set(o),
      error: (err) => this.error.set(err?.error?.detail ?? 'Pedido no encontrado.'),
    });
    this.service.items(id).subscribe({
      next: (i) => this.items.set(i),
      error: () => {},
    });
  }

  statusLabel(status: OrderStatus): string {
    return this.labels[status];
  }

  deliveryLabel(method: DeliveryMethod): string {
    return DELIVERY_METHOD_LABELS[method] ?? String(method);
  }

  confirmPayment(approved: boolean): void {
    const order = this.order();
    if (!order) {
      return;
    }
    this.busy.set(true);
    this.service.confirmPayment(order.id, approved).subscribe({
      next: (o) => {
        this.order.set(o);
        this.notify.success(approved ? 'Pago marcado como aprobado.' : 'Pago marcado como rechazado.');
        this.busy.set(false);
      },
      error: (err) => {
        this.notify.error(err?.error?.detail ?? 'No se pudo actualizar el pago.');
        this.busy.set(false);
      },
    });
  }

  changeStatus(status: OrderStatus): void {
    const order = this.order();
    if (!order) {
      return;
    }
    // Refunds are NOT processed automatically — warn before flipping the status so the
    // admin doesn't assume the money was returned.
    if (
      status === OrderStatus.Refunded &&
      !confirm(
        'El reembolso NO se procesa automáticamente.\n\n' +
          'Devolvé el dinero manualmente en Mercado Pago / dLocal y recién después marcá ' +
          'el pedido como reembolsado. Esto cambia el estado y marca el pago como ' +
          'reembolsado. Si el pedido todavía no fue enviado, el stock reservado se libera; ' +
          'si ya fue enviado, el stock NO se repone automáticamente.\n\n' +
          '¿Ya hiciste el reembolso y querés continuar?',
      )
    ) {
      return;
    }
    this.busy.set(true);
    this.service.updateStatus(order.id, status).subscribe({
      next: (o) => {
        this.order.set(o);
        this.notify.success(`Estado cambiado a ${this.statusLabel(status)}.`);
        this.busy.set(false);
      },
      error: (err) => {
        this.notify.error(err?.error?.detail ?? 'Transición inválida.');
        this.busy.set(false);
      },
    });
  }
}
