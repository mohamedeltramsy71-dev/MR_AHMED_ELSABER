import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { ToastService } from '../../core/services/toast.service';

@Component({
    selector: 'app-toast-host',
    changeDetection: ChangeDetectionStrategy.OnPush,
    template: `
    <div class="toasts" role="status" aria-live="polite">
      @for (t of toast.toasts(); track t.id) {
        <div class="toast" [class]="'toast toast--' + t.kind">
          <i class="pi" [class.pi-check-circle]="t.kind === 'success'"
             [class.pi-times-circle]="t.kind === 'error'" [class.pi-info-circle]="t.kind === 'info'"></i>
          <span>{{ t.message }}</span>
          <button type="button" (click)="toast.dismiss(t.id)" aria-label="إغلاق"><i class="pi pi-times"></i></button>
        </div>
      }
    </div>
  `,
    styles: `
    .toasts {
      position: fixed; z-index: 2000; display: flex; flex-direction: column; gap: var(--space-2);
      inset-inline: var(--gutter); bottom: calc(76px + env(safe-area-inset-bottom));
      max-width: 420px; margin-inline: auto; pointer-events: none;
    }
    @media (min-width: 1024px) {
      .toasts { inset-inline-start: 24px; inset-inline-end: auto; margin-inline: 0; bottom: 24px; width: 380px; }
    }
    .toast {
      display: flex; align-items: center; gap: var(--space-3); padding: var(--space-3) var(--space-4);
      border-radius: var(--radius-md); background: #fff; border: 1px solid var(--border-color);
      box-shadow: var(--shadow-lg); pointer-events: auto; font-weight: 600;
      > span { flex: 1; }
      > .pi { font-size: 1.25rem; }
      button { border: 0; background: transparent; color: var(--gray-500); cursor: pointer; min-width: 32px; min-height: 32px; border-radius: 50%; }
      button:hover { background: var(--gray-100); }
      &--success { border-color: var(--success-200); > .pi { color: var(--success-600); } }
      &--error   { border-color: var(--error-200);   > .pi { color: var(--error-600); } }
      &--info    { > .pi { color: var(--primary-600); } }
    }
  `,
})
export class ToastHost {
    protected readonly toast = inject(ToastService);
}