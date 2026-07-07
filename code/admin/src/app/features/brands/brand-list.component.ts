import { Component, OnInit, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { BrandService } from '../../core/services/brand.service';
import { NotificationService } from '../../core/services/notification.service';
import { Brand } from '../../core/models/catalog.models';
import { FieldErrorComponent } from '../../shared/field-error/field-error.component';

@Component({
  selector: 'app-brand-list',
  imports: [ReactiveFormsModule, FieldErrorComponent],
  templateUrl: './brand-list.component.html',
})
export class BrandListComponent implements OnInit {
  private readonly service = inject(BrandService);
  private readonly notify = inject(NotificationService);
  private readonly fb = inject(FormBuilder);

  readonly brands = signal<Brand[]>([]);
  readonly editingId = signal<string | null>(null);
  readonly loading = signal(false);
  readonly saving = signal(false);

  readonly form = this.fb.nonNullable.group({
    name: ['', Validators.required],
  });

  ngOnInit(): void {
    this.load();
  }

  load(): void {
    this.loading.set(true);
    this.service.list().subscribe({
      next: (b) => {
        this.brands.set(b);
        this.loading.set(false);
      },
      error: () => {
        this.notify.error('No se pudieron cargar las marcas.');
        this.loading.set(false);
      },
    });
  }

  edit(brand: Brand): void {
    this.editingId.set(brand.id);
    this.form.setValue({ name: brand.name });
  }

  cancel(): void {
    this.editingId.set(null);
    this.form.reset({ name: '' });
  }

  save(): void {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }
    this.saving.set(true);
    const body = this.form.getRawValue();
    const id = this.editingId();
    const req = id ? this.service.update(id, body) : this.service.create(body);
    req.subscribe({
      next: () => {
        this.notify.success(id ? 'Marca actualizada.' : 'Marca creada.');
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

  remove(brand: Brand): void {
    if (!confirm(`¿Eliminar la marca "${brand.name}"?`)) {
      return;
    }
    this.service.remove(brand.id).subscribe({
      next: () => {
        this.notify.success('Marca eliminada.');
        this.load();
      },
      error: (err) => this.notify.error(err?.error?.detail ?? 'No se pudo eliminar.'),
    });
  }
}
