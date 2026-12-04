const HAS_TZ = /(Z|[+-]\d{2}:?\d{2})$/i;

/** تاريخ من الباك (UTC). لو جه بدون Z نعتبره UTC برضه. */
export function parseUtc(iso: string | null | undefined): Date | null {
    if (!iso) return null;
    const d = new Date(HAS_TZ.test(iso) ? iso : `${iso}Z`);
    return Number.isNaN(d.getTime()) ? null : d;
}

const cairoDateFmt = new Intl.DateTimeFormat('ar-EG', {
    timeZone: 'Africa/Cairo', day: 'numeric', month: 'long', year: 'numeric',
});
const cairoTodayFmt = new Intl.DateTimeFormat('ar-EG', {
    timeZone: 'Africa/Cairo', weekday: 'long', day: 'numeric', month: 'long', year: 'numeric',
});
const relative = new Intl.RelativeTimeFormat('ar', { numeric: 'auto' });

export function cairoDate(value: Date | string | null | undefined): string {
    const d = value instanceof Date ? value : parseUtc(value);
    return d ? cairoDateFmt.format(d) : '';
}

/** الخميس، ١٢ نوفمبر ٢٠٢٦ */
export function cairoToday(): string {
    return cairoTodayFmt.format(new Date());
}

/** قبل ١٥ دقيقة / أمس / قبل ٣ أيام، وبعد 30 يوم التاريخ نفسه */
export function timeAgo(iso: string | null | undefined, now = Date.now()): string {
    const d = parseUtc(iso);
    if (!d) return '';
    const sec = Math.round((d.getTime() - now) / 1000);
    const abs = Math.abs(sec);
    if (abs < 60) return 'الآن';
    if (abs < 3600) return relative.format(Math.round(sec / 60), 'minute');
    if (abs < 86400) return relative.format(Math.round(sec / 3600), 'hour');
    if (abs < 86400 * 30) return relative.format(Math.round(sec / 86400), 'day');
    return cairoDate(d);
}