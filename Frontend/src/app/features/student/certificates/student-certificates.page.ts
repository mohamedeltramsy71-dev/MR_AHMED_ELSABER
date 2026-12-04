import { HttpClient } from '@angular/common/http';
import { ChangeDetectionStrategy, Component, DOCUMENT, computed, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { finalize } from 'rxjs';
import { CertificateDto } from '../../../core/api/models';
import { ToastService } from '../../../core/services/toast.service';
import { cairoDate, parseUtc } from '../../../core/utils/date.utils';
import { toApiError } from '../../../core/utils/error-mapper';
import { safeName, saveBlob } from '../../../core/utils/file.utils';
import { StudentBadgesStore } from '../../../layout/student-badges.store';

@Component({
    selector: 'app-student-certificates-page',
    imports: [RouterLink],
    changeDetection: ChangeDetectionStrategy.OnPush,
    templateUrl: './student-certificates.page.html',
    styleUrl: './student-certificates.page.scss',
})
export class StudentCertificatesPage {
    private readonly http = inject(HttpClient);
    private readonly toast = inject(ToastService);
    private readonly badges = inject(StudentBadgesStore);
    private readonly origin = inject(DOCUMENT).location.origin;

    protected readonly data = signal<CertificateDto[] | null>(null);
    protected readonly failed = signal(false);
    protected readonly claimingId = signal<number | null>(null);
    protected readonly downloadingId = signal<number | null>(null);
    protected readonly copiedId = signal<number | null>(null);

    protected readonly all = computed(() => this.data() ?? []);
    protected readonly available = computed(() => this.all().filter((c) => c.status === 'Available'));
    protected readonly claimed = computed(() =>
        this.all()
            .filter((c) => c.status === 'Claimed')
            .sort((a, b) => (parseUtc(b.claimedAt)?.getTime() ?? 0) - (parseUtc(a.claimedAt)?.getTime() ?? 0)),
    );

    constructor() {
        this.load();
    }

    protected load(): void {
        this.failed.set(false);
        this.data.set(null);
        this.http.get<CertificateDto[]>('/api/student/certificates').subscribe({
            next: (l) => this.data.set(l ?? []),
            error: () => this.failed.set(true),
        });
    }

    protected date(iso: string | null | undefined): string { return cairoDate(iso); }

    protected claim(c: CertificateDto): void {
        if (this.claimingId() !== null) return;
        this.claimingId.set(c.id!);
        this.http
            .post<CertificateDto>(`/api/student/certificates/${c.id}/claim`, null)
            .pipe(finalize(() => this.claimingId.set(null)))
            .subscribe({
                next: (res) => {
                    this.data.update((l) => (l ?? []).map((x) => (x.id === c.id ? { ...x, ...res } : x)));
                    this.badges.refresh();
                    this.toast.success('تم استلام الشهادة، تقدر تحمّلها دلوقتي');
                },
                error: (err) => {
                    const e = toApiError(err);
                    if (e.code === 'REVIEW_REQUIRED') {
                        this.data.update((l) => (l ?? []).map((x) => (x.id === c.id ? { ...x, needsReview: true, canClaim: false } : x)));
                    }
                    this.toast.error(e.message);
                },
            });
    }

    protected download(c: CertificateDto): void {
        if (this.downloadingId() !== null) return;
        this.downloadingId.set(c.id!);
        this.http
            .get(`/api/student/certificates/${c.id}/download`, { responseType: 'blob' })
            .pipe(finalize(() => this.downloadingId.set(null)))
            .subscribe({
                next: (blob) => saveBlob(blob, `${safeName(c.certificateNumber)}.pdf`, 'application/pdf'),
                error: (err) => this.toast.error(toApiError(err).message),
            });
    }

    protected async copyLink(c: CertificateDto): Promise<void> {
        try {
            await navigator.clipboard.writeText(`${this.origin}/verify/${c.certificateNumber}`);
            this.copiedId.set(c.id!);
            setTimeout(() => this.copiedId.update((v) => (v === c.id ? null : v)), 1800);
        } catch {
            this.toast.error('تعذّر النسخ، انسخ الرابط يدويًا');
        }
    }
}