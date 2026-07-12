import { Component, inject } from '@angular/core';
import { RouterLink, RouterLinkActive, RouterOutlet, Router } from '@angular/router';
import { AuthService } from '../../core/services/auth.service';
import { ToastComponent } from '../../shared/toast/toast.component';

@Component({
  selector: 'app-layout',
  imports: [RouterOutlet, RouterLink, RouterLinkActive, ToastComponent],
  templateUrl: './layout.component.html',
  styleUrl: './layout.component.scss',
})
export class LayoutComponent {
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);

  readonly user = this.auth.user;

  readonly nav = [
    { path: '/dashboard', label: 'Panel' },
    { path: '/products', label: 'Productos' },
    { path: '/categories', label: 'Categorías' },
    { path: '/brands', label: 'Marcas' },
    { path: '/sections', label: 'Secciones' },
    { path: '/promotions', label: 'Promociones' },
    { path: '/orders', label: 'Pedidos' },
    { path: '/import', label: 'Importar' },
    { path: '/activity', label: 'Registro de actividad' },
  ];

  logout(): void {
    this.auth.logout();
    this.router.navigate(['/login']);
  }
}
