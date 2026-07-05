import { Component, inject } from '@angular/core';
import { NotificationService } from '../../core/services/notification.service';

@Component({
  selector: 'app-toast',
  imports: [],
  template: `
    <div class="toast-stack">
      @for (t of notifications.toasts(); track t.id) {
        <div class="toast" [class.error]="t.kind === 'error'" (click)="notifications.dismiss(t.id)">
          {{ t.message }}
        </div>
      }
    </div>
  `,
  styles: [`
    .toast-stack {
      position: fixed;
      top: 1rem;
      right: 1rem;
      display: flex;
      flex-direction: column;
      gap: 0.5rem;
      z-index: 1000;
    }
    .toast {
      background: var(--success);
      color: #fff;
      padding: 0.7rem 1rem;
      border-radius: var(--radius);
      box-shadow: 0 4px 14px rgba(0, 0, 0, 0.18);
      cursor: pointer;
      max-width: 340px;
      font-size: 0.9rem;
      animation: slide-in 0.15s ease-out;
    }
    .toast.error { background: var(--danger); }
    @keyframes slide-in {
      from { transform: translateX(20px); opacity: 0; }
      to { transform: translateX(0); opacity: 1; }
    }
  `],
})
export class ToastComponent {
  readonly notifications = inject(NotificationService);
}
