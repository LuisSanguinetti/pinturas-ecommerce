import { Component, OnInit, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { SectionService } from '../../core/services/section.service';
import { NotificationService } from '../../core/services/notification.service';
import { Section } from '../../core/models/catalog.models';
import { FieldErrorComponent } from '../../shared/field-error/field-error.component';

@Component({
  selector: 'app-section-list',
  imports: [ReactiveFormsModule, FieldErrorComponent],
  templateUrl: './section-list.component.html',
})
export class SectionListComponent implements OnInit {
  private readonly service = inject(SectionService);
  private readonly notify = inject(NotificationService);
  private readonly fb = inject(FormBuilder);

  readonly sections = signal<Section[]>([]);
  readonly editingId = signal<string | null>(null);
  readonly loading = signal(false);
  readonly saving = signal(false);

  readonly form = this.fb.nonNullable.group({
    name: ['', Validators.required],
    slug: ['', Validators.required],
  });

  ngOnInit(): void {
    this.load();
  }

  load(): void {
    this.loading.set(true);
    this.service.list().subscribe({
      next: (s) => {
        this.sections.set(s);
        this.loading.set(false);
      },
      error: () => {
        this.notify.error('No se pudieron cargar las secciones.');
        this.loading.set(false);
      },
    });
  }

  edit(section: Section): void {
    this.editingId.set(section.id);
    this.form.setValue({ name: section.name, slug: section.slug });
  }

  cancel(): void {
    this.editingId.set(null);
    this.form.reset({ name: '', slug: '' });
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
        this.notify.success(id ? 'Sección actualizada.' : 'Sección creada.');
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

  remove(section: Section): void {
    if (!confirm(`¿Eliminar la sección "${section.name}"?`)) {
      return;
    }
    this.service.remove(section.id).subscribe({
      next: () => {
        this.notify.success('Sección eliminada.');
        this.load();
      },
      error: (err) => this.notify.error(err?.error?.detail ?? 'No se pudo eliminar.'),
    });
  }
}
