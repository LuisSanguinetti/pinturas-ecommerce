import { Component, OnInit, inject, signal } from '@angular/core';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { DecimalPipe } from '@angular/common';
import { forkJoin } from 'rxjs';
import { ProductService } from '../../core/services/product.service';
import { SectionService } from '../../core/services/section.service';
import { CategoryService } from '../../core/services/category.service';
import { BrandService } from '../../core/services/brand.service';
import { NotificationService } from '../../core/services/notification.service';
import { Brand, Category, Section, Variant } from '../../core/models/catalog.models';
import { FieldErrorComponent } from '../../shared/field-error/field-error.component';

@Component({
  selector: 'app-product-form',
  imports: [ReactiveFormsModule, RouterLink, DecimalPipe, FieldErrorComponent],
  templateUrl: './product-form.component.html',
})
export class ProductFormComponent implements OnInit {
  private readonly fb = inject(FormBuilder);
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly service = inject(ProductService);
  private readonly sectionService = inject(SectionService);
  private readonly categoryService = inject(CategoryService);
  private readonly brandService = inject(BrandService);
  private readonly notify = inject(NotificationService);

  readonly id = signal<string | null>(null);
  readonly sections = signal<Section[]>([]);
  readonly categories = signal<Category[]>([]);
  readonly brands = signal<Brand[]>([]);
  readonly variants = signal<Variant[]>([]);
  readonly saving = signal(false);

  readonly form = this.fb.nonNullable.group({
    code: ['', Validators.required],
    name: ['', Validators.required],
    description: [''],
    sectionId: [''],
    categoryId: [''],
    brandId: [''],
    basePrice: [0, [Validators.required, Validators.min(0)]],
    ivaRate: [0.22, [Validators.required, Validators.min(0), Validators.max(1)]],
    imesiRate: [0, [Validators.required, Validators.min(0), Validators.max(1)]],
    imageUrl: [''],
  });

  readonly variantForm = this.fb.nonNullable.group({
    sku: ['', Validators.required],
    color: ['', Validators.required],
    sizeLiters: [1, [Validators.required, Validators.min(0)]],
    priceOverride: [null as number | null],
    initialStock: [0, [Validators.min(0)]],
  });

  ngOnInit(): void {
    forkJoin({
      sections: this.sectionService.list(),
      categories: this.categoryService.list(),
      brands: this.brandService.list(),
    }).subscribe(({ sections, categories, brands }) => {
      this.sections.set(sections);
      this.categories.set(categories);
      this.brands.set(brands);
    });

    const id = this.route.snapshot.paramMap.get('id');
    if (id) {
      this.id.set(id);
      this.service.get(id).subscribe((p) => {
        this.form.patchValue({
          code: p.code,
          name: p.name,
          description: p.description ?? '',
          sectionId: p.sectionId ?? '',
          categoryId: p.categoryId ?? '',
          brandId: p.brandId ?? '',
          basePrice: p.basePrice,
          ivaRate: p.ivaRate,
          imesiRate: p.imesiRate,
          imageUrl: p.imageUrl ?? '',
        });
      });
      this.loadVariants();
    }
  }

  private loadVariants(): void {
    const id = this.id();
    if (id) {
      this.service.listVariants(id).subscribe((v) => this.variants.set(v));
    }
  }

  save(): void {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }
    this.saving.set(true);
    const raw = this.form.getRawValue();
    const body = {
      code: raw.code,
      name: raw.name,
      description: raw.description || null,
      sectionId: raw.sectionId || null,
      categoryId: raw.categoryId || null,
      brandId: raw.brandId || null,
      basePrice: raw.basePrice,
      ivaRate: raw.ivaRate,
      imesiRate: raw.imesiRate,
      imageUrl: raw.imageUrl || null,
    };
    const id = this.id();
    const req = id ? this.service.update(id, body) : this.service.create(body);
    req.subscribe({
      next: (p) => {
        this.notify.success(id ? 'Producto guardado.' : 'Producto creado.');
        this.saving.set(false);
        if (!id) {
          this.router.navigate(['/products', p.id]);
        }
      },
      error: (err) => {
        this.notify.error(err?.error?.detail ?? 'No se pudo guardar.');
        this.saving.set(false);
      },
    });
  }

  addVariant(): void {
    const id = this.id();
    if (!id || this.variantForm.invalid) {
      this.variantForm.markAllAsTouched();
      return;
    }
    this.service.addVariant(id, this.variantForm.getRawValue()).subscribe({
      next: () => {
        this.notify.success('Variante agregada.');
        this.variantForm.reset({ sku: '', color: '', sizeLiters: 1, priceOverride: null, initialStock: 0 });
        this.loadVariants();
      },
      error: (err) => this.notify.error(err?.error?.detail ?? 'No se pudo agregar la variante.'),
    });
  }

  removeVariant(variant: Variant): void {
    if (!confirm(`¿Eliminar la variante "${variant.sku}"?`)) {
      return;
    }
    this.service.removeVariant(variant.id).subscribe({
      next: () => {
        this.notify.success('Variante eliminada.');
        this.loadVariants();
      },
      error: (err) => this.notify.error(err?.error?.detail ?? 'No se pudo eliminar la variante.'),
    });
  }

  setStock(variant: Variant, value: string): void {
    const qty = Number(value);
    if (Number.isNaN(qty) || qty < 0) {
      return;
    }
    this.service.setStock(variant.id, qty).subscribe({
      next: () => this.notify.success('Stock actualizado.'),
      error: (err) => this.notify.error(err?.error?.detail ?? 'No se pudo actualizar el stock.'),
    });
  }
}
