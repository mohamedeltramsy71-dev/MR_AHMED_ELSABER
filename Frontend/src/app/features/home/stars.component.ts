import { ChangeDetectionStrategy, Component, input } from '@angular/core';

@Component({
    selector: 'app-stars',
    changeDetection: ChangeDetectionStrategy.OnPush,
    template: `
        <span class="st" role="img" [attr.aria-label]="'التقييم ' + value() + ' من 5'">
            @for (n of [1, 2, 3, 4, 5]; track n) {
                <i class="pi" [class.pi-star-fill]="n <= value()" [class.pi-star]="n > value()" [class.on]="n <= value()"></i>
            }
        </span>
    `,
    styles: `
        .st { display: inline-flex; gap: 2px; direction: ltr; color: var(--gray-300); }
        .on { color: var(--warning-500); }
    `,
})
export class StarsComponent {
    readonly value = input(0);
}