import { Component, inject } from '@angular/core';
import { RouterLink } from '@angular/router';
import { AuthService } from '../../core/services/auth.service';

@Component({
  selector: 'app-dashboard',
  imports: [RouterLink],
  template: `
    <h1>Panel</h1>
    <p class="muted">Bienvenido, {{ user()?.fullName ?? user()?.email }}.</p>

    <div class="cards">
      <a class="panel card" routerLink="/products"><h3>Productos</h3><span class="muted">Catálogo y variantes</span></a>
      <a class="panel card" routerLink="/orders"><h3>Pedidos</h3><span class="muted">Entregas y pagos</span></a>
      <a class="panel card" routerLink="/promotions"><h3>Promociones</h3><span class="muted">Descuentos</span></a>
      <a class="panel card" routerLink="/import"><h3>Importar</h3><span class="muted">Sembrar desde MVD Factura</span></a>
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
