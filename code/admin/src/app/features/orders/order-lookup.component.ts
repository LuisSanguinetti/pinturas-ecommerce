import { Component, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Router } from '@angular/router';

@Component({
  selector: 'app-order-lookup',
  imports: [ReactiveFormsModule],
  template: `
    <div class="toolbar"><h1>Pedidos</h1></div>

    <div class="panel" style="max-width: 520px">
      <h3>Abrir un pedido</h3>
      <p class="muted">
        Ingresá el ID de un pedido para verlo y gestionarlo (confirmación de pago, cambios de estado).
      </p>
      <form [formGroup]="form" (ngSubmit)="open()">
        <div class="field">
          <label>ID del pedido</label>
          <input formControlName="id" placeholder="00000000-0000-0000-0000-000000000000" />
        </div>
        <button type="submit">Abrir pedido</button>
      </form>

      <p class="muted" style="margin-top: 1rem; font-size: 0.8rem">
        Nota: una lista paginada de "todos los pedidos" requiere un endpoint de admin en el backend
        (<code>GET /api/orders</code>) que todavía no existe — ver los TODO del backend.
        Por ahora, los pedidos se abren por ID.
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
