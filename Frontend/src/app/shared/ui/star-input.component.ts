import { ChangeDetectionStrategy, Component, input, model, signal } from '@angular/core';

@Component({
    selector: 'app-star-input',
    changeDetection: ChangeDetectionStrategy.OnPush,
    host: { '[class.lg]': "size() === 'lg'" },
    template: `
    <div class="stars" role="radiogroup" [attr.aria-label]="label()">
      @for (i of stars; track i) {
        <button type="button" role="radio" [attr.aria-checked]="value() === i" [attr.aria-label]="i + ' من 5'"
          [class.is-on]="(hover() ?? value() ?? 0) >= i" (click)="pick(i)" (mouseenter)="hover.set(i)" (mouseleave)="hover.set(null)">
          <i class="pi" [class.pi-star-fill]="(hover() ?? value() ?? 0) >= i" [class.pi-star]="(hover() ?? value() ?? 0) < i"></i>
        </button>
      }
    </div>
  `,
    styles: `
    .stars { display: inline-flex; gap: 2px; direction: ltr; }
    button { display: grid; place-items: center; width: 40px; height: 40px; padding: 0; border: 0; border-radius: var(--radius-md); background: transparent; color: var(--gray-300); font-size: 1.4rem; cursor: pointer; transition: transform 0.1s; }
    button:hover { transform: scale(1.12); }
    button.is-on { color: var(--warning-400); }
    :host(.lg) button { width: 52px; height: 52px; font-size: 2rem; }
  `,
})
export class StarInputComponent {
    readonly value = model<number | null>(null);
    readonly clearable = input(false);
    readonly label = input('التقييم');
    readonly size = input<'md' | 'lg'>('md');

    protected readonly stars = [1, 2, 3, 4, 5];
    protected readonly hover = signal<number | null>(null);

    protected pick(i: number): void {
        this.value.set(this.clearable() && this.value() === i ? null : i);
    }
}