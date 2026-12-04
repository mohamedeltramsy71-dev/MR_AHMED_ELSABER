import { DecimalPipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, computed, input, output } from '@angular/core';

@Component({
    selector: 'app-pager',
    imports: [DecimalPipe],
    changeDetection: ChangeDetectionStrategy.OnPush,
    templateUrl: './pager.component.html',
    styleUrl: './pager.component.scss',
})
export class PagerComponent {
    readonly page = input.required<number>();
    readonly pageSize = input.required<number>();
    readonly total = input.required<number>();
    readonly sizes = input<number[]>([10, 20, 50]);
    readonly noun = input('عنصر');

    readonly pageChange = output<number>();
    readonly sizeChange = output<number>();

    protected readonly pages = computed(() =>
        Math.max(1, Math.ceil(this.total() / Math.max(1, this.pageSize()))),
    );
    protected readonly from = computed(() =>
        this.total() === 0 ? 0 : (this.page() - 1) * this.pageSize() + 1,
    );
    protected readonly to = computed(() => Math.min(this.total(), this.page() * this.pageSize()));

    /** أرقام الصفحات مع فجوات (0 = نقاط) */
    protected readonly list = computed<number[]>(() => {
        const p = this.page();
        const n = this.pages();
        const set = new Set<number>([1, n, p - 1, p, p + 1]);
        if (p <= 3) [2, 3, 4].forEach((x) => set.add(x));
        if (p >= n - 2) [n - 1, n - 2, n - 3].forEach((x) => set.add(x));
        const sorted = [...set].filter((x) => x >= 1 && x <= n).sort((a, b) => a - b);
        const out: number[] = [];
        sorted.forEach((x, i) => {
            if (i > 0 && x - sorted[i - 1] > 1) out.push(0);
            out.push(x);
        });
        return out;
    });

    protected go(p: number): void {
        const target = Math.min(Math.max(1, p), this.pages());
        if (target !== this.page()) this.pageChange.emit(target);
    }
}