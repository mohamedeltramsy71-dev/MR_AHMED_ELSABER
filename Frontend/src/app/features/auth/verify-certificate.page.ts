import { HttpClient } from '@angular/common/http';
import { ChangeDetectionStrategy, Component, DOCUMENT, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { VerifyCertificateDto } from '../../core/api/models';
import { cairoDate } from '../../core/utils/date.utils';

type State = 'idle' | 'loading' | 'valid' | 'invalid' | 'error';

const clean = (v: string) => v.trim().toUpperCase().replace(/\s+/g, '');

@Component({
    selector: 'app-verify-certificate-page',
    imports: [RouterLink],
    changeDetection: ChangeDetectionStrategy.OnPush,
    templateUrl: './verify-certificate.page.html',
    styleUrl: './verify-certificate.page.scss',
})
export class VerifyCertificatePage {
    private readonly http = inject(HttpClient);
    private readonly route = inject(ActivatedRoute);
    private readonly router = inject(Router);
    private readonly origin = inject(DOCUMENT).location.origin;

    protected readonly input = signal('');
    protected readonly state = signal<State>('idle');
    protected readonly result = signal<VerifyCertificateDto | null>(null);
    protected readonly inputError = signal<string | null>(null);
    protected readonly copied = signal(false);
    private current = '';
    private seq = 0;

    constructor() {
        this.route.paramMap.pipe(takeUntilDestroyed()).subscribe((p) => {
            const n = clean(p.get('number') ?? '');
            this.current = n;
            this.input.set(n);
            if (n) this.check(n);
            else {
                this.state.set('idle');
                this.result.set(null);
            }
        });
    }

    protected submit(): void {
        const n = clean(this.input());
        this.inputError.set(null);
        if (!/^[A-Z0-9-]{4,30}$/.test(n)) {
            this.inputError.set('رقم الشهادة غير صحيح، مثال: LMS-2026-AB12CD');
            return;
        }
        if (n === this.current) this.check(n);
        else void this.router.navigate(['/verify', n]);
    }

    private check(n: string): void {
        const id = ++this.seq; // نتجاهل أي رد قديم
        this.state.set('loading');
        this.result.set(null);
        this.http.get<VerifyCertificateDto>(`/api/certificates/verify/${encodeURIComponent(n)}`).subscribe({
            next: (r) => {
                if (id !== this.seq) return;
                this.result.set(r);
                this.state.set(r.isValid === false ? 'invalid' : 'valid');
            },
            error: (err: { status?: number }) => {
                if (id !== this.seq) return;
                this.state.set(err?.status === 404 ? 'invalid' : 'error');
            },
        });
    }

    protected date(iso: string | null | undefined): string { return cairoDate(iso); }

    protected async copyLink(): Promise<void> {
        try {
            await navigator.clipboard.writeText(`${this.origin}/verify/${this.current}`);
            this.copied.set(true);
            setTimeout(() => this.copied.set(false), 1800);
        } catch {
            /* ignore */
        }
    }
}