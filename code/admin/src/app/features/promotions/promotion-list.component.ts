import { Component, OnInit, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { DatePipe } from '@angular/common';
import { forkJoin } from 'rxjs';
import { PromotionService } from '../../core/services/promotion.service';
import { NotificationService } from '../../core/services/notification.service';
import { BrandService } from '../../core/services/brand.service';
import { CategoryService } from '../../core/services/category.service';
import { ProductService } from '../../core/services/product.service';
import { SectionService } from '../../core/services/section.service';
import { Brand, Category, Product, Section } from '../../core/models/catalog.models';
import { DiscountType, Promotion, PromotionTarget, PromotionTargetType } from '../../core/models/promotion.models';
import { FieldErrorComponent } from '../../shared/field-error/field-error.component';

@Component({
  selector: 'app-promotion-list',
  imports: [ReactiveFormsModule, DatePipe, FieldErrorComponent],
  templateUrl: './promotion-list.component.html',
})
export class PromotionListComponent implements OnInit {
  private readonly service = inject(PromotionService);
  private readonly notify = inject(NotificationService);
  private readonly fb = inject(FormBuilder);
  private readonly brandService = inject(BrandService);
  private readonly categoryService = inject(CategoryService);
  private readonly productService = inject(ProductService);
  private readonly sectionService = inject(SectionService);

  readonly DiscountType = DiscountType;
  readonly PromotionTargetType = PromotionTargetType;
  readonly promotions = signal<Promotion[]>([]);
  readonly sections = signal<Section[]>([]);
  readonly categories = signal<Category[]>([]);
  readonly brands = signal<Brand[]>([]);
  readonly products = signal<Product[]>([]);
  readonly selectedTargets = signal<PromotionTarget[]>([]);
  readonly editingId = signal<string | null>(null);
  readonly loading = signal(false);
  readonly saving = signal(false);

  readonly form = this.fb.nonNullable.group({
    name: ['', Validators.required],
    discountType: [DiscountType.Percentage, Validators.required],
    value: [0, [Validators.required, Validators.min(0)]],
    startsAt: ['', Validators.required],
    endsAt: ['', Validators.required],
    stackable: [false],
  });

  readonly targetForm = this.fb.nonNullable.group({
    targetType: [PromotionTargetType.Section],
    targetId: [''],
  });

  ngOnInit(): void {
    this.loadCatalog();
    this.load();
  }

  loadCatalog(): void {
    forkJoin({
      sections: this.sectionService.list(),
      categories: this.categoryService.list(),
      brands: this.brandService.list(),
    }).subscribe({
      next: ({ sections, categories, brands }) => {
        this.sections.set(sections);
        this.categories.set(categories);
        this.brands.set(brands);
      },
      error: () => this.notify.error('No se pudieron cargar los alcances de promociones.'),
    });
    this.loadProducts();
  }

  private loadProducts(page = 1, accumulated: Product[] = []): void {
    this.productService.list({ page, pageSize: 100 }).subscribe({
      next: (result) => {
        const products = [...accumulated, ...result.items];
        this.products.set(products);
        if (products.length < result.total) {
          this.loadProducts(page + 1, products);
        }
      },
      error: () => this.notify.error('No se pudieron cargar los productos para promociones.'),
    });
  }

  load(): void {
    this.loading.set(true);
    this.service.listAll().subscribe({
      next: (p) => {
        this.promotions.set(p);
        this.loading.set(false);
      },
      error: () => {
        this.notify.error('No se pudieron cargar las promociones.');
        this.loading.set(false);
      },
    });
  }

  typeLabel(type: DiscountType): string {
    return type === DiscountType.Percentage ? 'Porcentaje' : 'Fijo';
  }

  targetTypeLabel(type: PromotionTargetType): string {
    switch (type) {
      case PromotionTargetType.Section:
        return 'Sección';
      case PromotionTargetType.Category:
        return 'Categoría';
      case PromotionTargetType.Brand:
        return 'Marca';
      case PromotionTargetType.Product:
        return 'Producto';
      default:
        return 'Toda la tienda';
    }
  }

  targetOptions(type: PromotionTargetType): { id: string; label: string }[] {
    switch (type) {
      case PromotionTargetType.Section:
        return this.sections().map((s) => ({ id: s.id, label: s.name }));
      case PromotionTargetType.Category:
        return this.categories().map((c) => ({ id: c.id, label: c.name }));
      case PromotionTargetType.Brand:
        return this.brands().map((b) => ({ id: b.id, label: b.name }));
      case PromotionTargetType.Product:
        return this.products().map((p) => ({ id: p.id, label: `${p.code} - ${p.name}` }));
      default:
        return [];
    }
  }

  targetLabel(target: PromotionTarget): string {
    const option = this.targetOptions(target.targetType).find((item) => item.id === target.targetId);
    return option?.label ?? 'Ítem eliminado';
  }

  scopeLabel(promo: Promotion): string {
    if (!promo.targets?.length) {
      return 'Toda la tienda';
    }
    return promo.targets
      .map((target) => `${this.targetTypeLabel(target.targetType)}: ${this.targetLabel(target)}`)
      .join(', ');
  }

  onTargetTypeChange(value: string): void {
    this.targetForm.controls.targetType.setValue(Number(value) as PromotionTargetType);
    this.targetForm.controls.targetId.setValue('');
  }

  currentTargetType(): PromotionTargetType {
    return Number(this.targetForm.controls.targetType.value) as PromotionTargetType;
  }

  addTarget(): void {
    const type = Number(this.targetForm.controls.targetType.value) as PromotionTargetType;
    const targetId = this.targetForm.controls.targetId.value;
    if (!targetId) {
      this.notify.error('Elegí un ítem para el alcance.');
      return;
    }

    if (this.selectedTargets().some((target) => target.targetType === type && target.targetId === targetId)) {
      this.notify.error('Ese alcance ya está agregado.');
      return;
    }

    this.selectedTargets.update((targets) => [...targets, { targetType: type, targetId }]);
    this.targetForm.controls.targetId.setValue('');
  }

  removeTarget(index: number): void {
    this.selectedTargets.update((targets) => targets.filter((_, i) => i !== index));
  }

  // A UTC ISO date (…Z) → the "YYYY-MM-DDTHH:mm" a datetime-local input expects, in
  // LOCAL wall-clock. Without this, editing shifted the dates by the local UTC offset
  // on every save (the input reads its value as local; save re-converts local→UTC).
  private toLocalInput(iso: string): string {
    const d = new Date(iso);
    return new Date(d.getTime() - d.getTimezoneOffset() * 60000).toISOString().substring(0, 16);
  }

  edit(promo: Promotion): void {
    this.editingId.set(promo.id);
    this.form.setValue({
      name: promo.name,
      discountType: promo.discountType,
      value: promo.value,
      startsAt: this.toLocalInput(promo.startsAt),
      endsAt: this.toLocalInput(promo.endsAt),
      stackable: promo.stackable,
    });
    this.selectedTargets.set([...(promo.targets ?? [])]);
  }

  cancel(): void {
    this.editingId.set(null);
    this.selectedTargets.set([]);
    this.targetForm.reset({ targetType: PromotionTargetType.Section, targetId: '' });
    this.form.reset({
      name: '',
      discountType: DiscountType.Percentage,
      value: 0,
      startsAt: '',
      endsAt: '',
      stackable: false,
    });
  }

  save(): void {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }
    if (this.targetForm.controls.targetId.value) {
      this.notify.error('Agregá el alcance seleccionado antes de guardar.');
      return;
    }

    this.saving.set(true);
    const raw = this.form.getRawValue();
    const body = {
      name: raw.name,
      discountType: Number(raw.discountType) as DiscountType,
      value: raw.value,
      startsAt: new Date(raw.startsAt).toISOString(),
      endsAt: new Date(raw.endsAt).toISOString(),
      stackable: raw.stackable,
      targets: this.selectedTargets(),
    };
    const id = this.editingId();
    const req = id ? this.service.update(id, body) : this.service.create(body);
    req.subscribe({
      next: (saved) => {
        if (body.targets.length > 0 && !saved.targets?.length) {
          this.notify.error('La API no devolvió alcances guardados. Reiniciá el backend y volvé a guardar la promoción.');
          this.saving.set(false);
          this.load();
          return;
        }

        this.notify.success(id ? 'Promoción actualizada.' : 'Promoción creada.');
        this.saving.set(false);
        this.cancel();
        this.load();
      },
      error: (err) => {
        this.notify.error(err?.error?.detail ?? 'No se pudo guardar.');
        this.saving.set(false);
      },
    });
  }

  remove(promo: Promotion): void {
    if (!confirm(`¿Eliminar la promoción "${promo.name}"?`)) {
      return;
    }
    this.service.remove(promo.id).subscribe({
      next: () => {
        this.notify.success('Promoción eliminada.');
        this.load();
      },
      error: (err) => this.notify.error(err?.error?.detail ?? 'No se pudo eliminar.'),
    });
  }
}
