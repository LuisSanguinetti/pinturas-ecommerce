import { Component, OnInit, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { DatePipe } from '@angular/common';
import { PromotionService } from '../../core/services/promotion.service';
import { NotificationService } from '../../core/services/notification.service';
import { DiscountType, Promotion } from '../../core/models/promotion.models';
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

  readonly DiscountType = DiscountType;
  readonly promotions = signal<Promotion[]>([]);
  readonly editingId = signal<string | null>(null);
  readonly loading = signal(false);
  readonly saving = signal(false);

  readonly form = this.fb.nonNullable.group({
    name: ['', Validators.required],
    discountType: [DiscountType.Percentage, Validators.required],
    value: [0, [Validators.required, Validators.min(0)]],
    startsAt: ['', Validators.required],
    endsAt: ['', Validators.required],
  });

  ngOnInit(): void {
    this.load();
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

  edit(promo: Promotion): void {
    this.editingId.set(promo.id);
    this.form.setValue({
      name: promo.name,
      discountType: promo.discountType,
      value: promo.value,
      startsAt: promo.startsAt.substring(0, 16),
      endsAt: promo.endsAt.substring(0, 16),
    });
  }

  cancel(): void {
    this.editingId.set(null);
    this.form.reset({ name: '', discountType: DiscountType.Percentage, value: 0, startsAt: '', endsAt: '' });
  }

  save(): void {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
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
    };
    const id = this.editingId();
    const req = id ? this.service.update(id, body) : this.service.create(body);
    req.subscribe({
      next: () => {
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
