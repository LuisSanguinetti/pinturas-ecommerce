import { Component, inject } from '@angular/core';
import { RouterLink } from '@angular/router';
import { AuthService } from '../../core/services/auth.service';

@Component({
  selector: 'app-dashboard',
  imports: [RouterLink],
  template: `
    <h1>Dashboard</h1>
    <p class="muted">Welcome, {{ user()?.fullName ?? user()?.email }}.</p>

    <div class="cards">
      <a class="panel card" routerLink="/products"><h3>Products</h3><span class="muted">Catalog & variants</span></a>
      <a class="panel card" routerLink="/orders"><h3>Orders</h3><span class="muted">Fulfilment & payments</span></a>
      <a class="panel card" routerLink="/promotions"><h3>Promotions</h3><span class="muted">Discounts</span></a>
      <a class="panel card" routerLink="/import"><h3>Import</h3><span class="muted">Seed from MVD Factura</span></a>
    </div>
  `,
  styles: [`
    .cards { display: grid; grid-template-columns: repeat(auto-fill, minmax(200px, 1fr)); gap: 1rem; margin-top: 1rem; }
    .card { display: block; }
    .card h3 { margin-bottom: 0.25rem; }
  `],
})
export class DashboardComponent {
  readonly user = inject(AuthService).user;
}
