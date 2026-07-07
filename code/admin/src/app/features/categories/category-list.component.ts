import { Component, OnInit, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { forkJoin } from 'rxjs';
import { CategoryService } from '../../core/services/category.service';
import { SectionService } from '../../core/services/section.service';
import { NotificationService } from '../../core/services/notification.service';
import { Category, Section } from '../../core/models/catalog.models';
import { FieldErrorComponent } from '../../shared/field-error/field-error.component';

@Component({
  selector: 'app-category-list',
  imports: [ReactiveFormsModule, FieldErrorComponent],
  templateUrl: './category-list.component.html',
})
export class CategoryListComponent implements OnInit {
  private readonly service = inject(CategoryService);
  private readonly sectionService = inject(SectionService);
  private readonly notify = inject(NotificationService);
  private readonly fb = inject(FormBuilder);

  readonly categories = signal<Category[]>([]);
  readonly sections = signal<Section[]>([]);
  readonly editingId = signal<string | null>(null);
  readonly loading = signal(false);
  readonly saving = signal(false);

  readonly form = this.fb.nonNullable.group({
    name: ['', Validators.required],
    slug: ['', Validators.required],
    sectionId: [''],
    parentCategoryId: [''],
  });

  ngOnInit(): void {
    this.load();
  }

  load(): void {
    this.loading.set(true);
    forkJoin({ categories: this.service.list(), sections: this.sectionService.list() }).subscribe({
      next: ({ categories, sections }) => {
        this.categories.set(categories);
        this.sections.set(sections);
        this.loading.set(false);
      },
      error: () => {
        this.notify.error('No se pudieron cargar las categorías.');
        this.loading.set(false);
      },
    });
  }

  sectionName(id: string | null): string {
    return this.sections().find((s) => s.id === id)?.name ?? '—';
  }

  categoryName(id: string | null): string {
    return this.categories().find((c) => c.id === id)?.name ?? '—';
  }

  edit(category: Category): void {
    this.editingId.set(category.id);
    this.form.setValue({
      name: category.name,
      slug: category.slug,
      sectionId: category.sectionId ?? '',
      parentCategoryId: category.parentCategoryId ?? '',
    });
  }

  cancel(): void {
    this.editingId.set(null);
    this.form.reset({ name: '', slug: '', sectionId: '', parentCategoryId: '' });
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
      slug: raw.slug,
      sectionId: raw.sectionId || null,
      parentCategoryId: raw.parentCategoryId || null,
    };
    const id = this.editingId();
    const req = id ? this.service.update(id, body) : this.service.create(body);
    req.subscribe({
      next: () => {
        this.notify.success(id ? 'Categoría actualizada.' : 'Categoría creada.');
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

  remove(category: Category): void {
    if (!confirm(`¿Eliminar la categoría "${category.name}"?`)) {
      return;
    }
    this.service.remove(category.id).subscribe({
      next: () => {
        this.notify.success('Categoría eliminada.');
        this.load();
      },
      error: (err) => this.notify.error(err?.error?.detail ?? 'No se pudo eliminar.'),
    });
  }
}
