import { Component, OnInit, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { DecimalPipe } from '@angular/common';
import { forkJoin } from 'rxjs';
import { ProductService } from '../../core/services/product.service';
import { SectionService } from '../../core/services/section.service';
import { BrandService } from '../../core/services/brand.service';
import { NotificationService } from '../../core/services/notification.service';
import { Brand, Product, Section } from '../../core/models/catalog.models';

@Component({
  selector: 'app-product-list',
  imports: [RouterLink, DecimalPipe],
  templateUrl: './product-list.component.html',
})
export class ProductListComponent implements OnInit {
  private readonly service = inject(ProductService);
  private readonly sectionService = inject(SectionService);
  private readonly brandService = inject(BrandService);
  private readonly notify = inject(NotificationService);

  readonly products = signal<Product[]>([]);
  readonly sections = signal<Section[]>([]);
  readonly brands = signal<Brand[]>([]);
  readonly loading = signal(false);

  readonly page = signal(1);
  readonly pageSize = 20;
  readonly total = signal(0);
  sectionFilter = '';

  ngOnInit(): void {
    forkJoin({ sections: this.sectionService.list(), brands: this.brandService.list() }).subscribe({
      next: ({ sections, brands }) => {
        this.sections.set(sections);
        this.brands.set(brands);
      },
    });
    this.load();
  }

  load(): void {
    this.loading.set(true);
    this.service
      .list({ sectionId: this.sectionFilter || undefined, page: this.page(), pageSize: this.pageSize })
      .subscribe({
        next: (res) => {
          this.products.set(res.items);
          this.total.set(res.total);
          this.loading.set(false);
        },
        error: () => {
          this.notify.error('No se pudieron cargar los productos.');
          this.loading.set(false);
        },
      });
  }

  onSectionChange(value: string): void {
    this.sectionFilter = value;
    this.page.set(1);
    this.load();
  }

  sectionName(id: string | null): string {
    return this.sections().find((s) => s.id === id)?.name ?? '—';
  }

  brandName(id: string | null): string {
    return this.brands().find((b) => b.id === id)?.name ?? '—';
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

  remove(product: Product): void {
    if (!confirm(`¿Eliminar el producto "${product.name}"?`)) {
      return;
    }
    this.service.remove(product.id).subscribe({
      next: () => {
        this.notify.success('Producto eliminado.');
        this.load();
      },
      error: (err) => this.notify.error(err?.error?.detail ?? 'No se pudo eliminar.'),
    });
  }
}
