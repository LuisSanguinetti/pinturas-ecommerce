import { Component, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Router } from '@angular/router';

@Component({
  selector: 'app-order-lookup',
  imports: [ReactiveFormsModule],
  template: `
    <div class="toolbar"><h1>Orders</h1></div>

    <div class="panel" style="max-width: 520px">
      <h3>Open an order</h3>
      <p class="muted">
        Enter an order ID to view and manage it (payment confirmation, status transitions).
      </p>
      <form [formGroup]="form" (ngSubmit)="open()">
        <div class="field">
          <label>Order ID</label>
          <input formControlName="id" placeholder="00000000-0000-0000-0000-000000000000" />
        </div>
        <button type="submit">Open order</button>
      </form>

      <p class="muted" style="margin-top: 1rem; font-size: 0.8rem">
        Note: a paginated "all orders" list needs a backend admin endpoint
        (<code>GET /api/orders</code>) that doesn't exist yet — see the backend TODOs.
        Until then, orders are opened by ID.
      </p>
    </div>
  `,
})
export class OrderLookupComponent {
  private readonly fb = inject(FormBuilder);
  private readonly router = inject(Router);

  readonly form = this.fb.nonNullable.group({
    id: ['', Validators.required],
  });

  open(): void {
    if (this.form.invalid) {
      return;
    }
    this.router.navigate(['/orders', this.form.getRawValue().id.trim()]);
  }
}
