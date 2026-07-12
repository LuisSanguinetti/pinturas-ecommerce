import { Component, Input } from '@angular/core';
import { AbstractControl } from '@angular/forms';

// Shows a short validation message for a control once it's been touched.
// Presentational only (@Input), per the Shared-layer convention.
@Component({
  selector: 'app-field-error',
  imports: [],
  template: `
    @if (control && control.invalid && control.touched) {
      <small class="field-error">{{ message }}</small>
    }
  `,
  styles: [`
    .field-error { color: var(--danger); font-size: 0.78rem; display: block; margin-top: 0.2rem; }
  `],
})
export class FieldErrorComponent {
  @Input() control: AbstractControl | null = null;

  get message(): string {
    const errors = this.control?.errors;
    if (!errors) {
      return '';
    }
    if (errors['required']) return 'Requerido.';
    if (errors['email']) return 'Ingresá un email válido.';
    if (errors['min']) return `Debe ser al menos ${errors['min'].min}.`;
    if (errors['max']) return `Debe ser como máximo ${errors['max'].max}.`;
    if (errors['minlength']) return `Muy corto (mín. ${errors['minlength'].requiredLength}).`;
    return 'Valor inválido.';
  }
}
