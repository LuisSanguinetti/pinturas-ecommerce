import { Routes } from '@angular/router';
import { authGuard } from './core/guards/auth.guard';
import { LayoutComponent } from './features/layout/layout.component';

export const routes: Routes = [
  {
    path: 'login',
    loadComponent: () => import('./features/login/login.component').then((m) => m.LoginComponent),
  },
  {
    path: '',
    component: LayoutComponent,
    canActivate: [authGuard],
    children: [
      { path: '', pathMatch: 'full', redirectTo: 'dashboard' },
      {
        path: 'dashboard',
        loadComponent: () => import('./features/dashboard/dashboard.component').then((m) => m.DashboardComponent),
      },
      {
        path: 'products',
        loadComponent: () => import('./features/products/product-list.component').then((m) => m.ProductListComponent),
      },
      {
        path: 'products/new',
        loadComponent: () => import('./features/products/product-form.component').then((m) => m.ProductFormComponent),
      },
      {
        path: 'products/:id',
        loadComponent: () => import('./features/products/product-form.component').then((m) => m.ProductFormComponent),
      },
      {
        path: 'categories',
        loadComponent: () => import('./features/categories/category-list.component').then((m) => m.CategoryListComponent),
      },
      {
        path: 'brands',
        loadComponent: () => import('./features/brands/brand-list.component').then((m) => m.BrandListComponent),
      },
      {
        path: 'sections',
        loadComponent: () => import('./features/sections/section-list.component').then((m) => m.SectionListComponent),
      },
      {
        path: 'promotions',
        loadComponent: () => import('./features/promotions/promotion-list.component').then((m) => m.PromotionListComponent),
      },
      {
        path: 'orders',
        loadComponent: () => import('./features/orders/order-list.component').then((m) => m.OrderListComponent),
      },
      {
        path: 'orders/:id',
        loadComponent: () => import('./features/orders/order-detail.component').then((m) => m.OrderDetailComponent),
      },
      {
        path: 'import',
        loadComponent: () => import('./features/import/import.component').then((m) => m.ImportComponent),
      },
      {
        path: 'activity',
        loadComponent: () => import('./features/audit/audit-log.component').then((m) => m.AuditLogComponent),
      },
    ],
  },
  { path: '**', redirectTo: '' },
];
