export function lessonsText(n: number): string {
    return n === 0 ? 'لا دروس' : n === 1 ? 'درس واحد' : n === 2 ? 'درسان' : n <= 10 ? `${n} دروس` : `${n} درسًا`;
}

export function quizzesText(n: number): string {
    return n === 0 ? 'لا اختبارات' : n === 1 ? 'اختبار واحد' : n === 2 ? 'اختباران' : n <= 10 ? `${n} اختبارات` : `${n} اختبارًا`;
}

/** 75 ← 1:15، و3725 ← 1:02:05 */
export function formatDuration(sec: number | null | undefined): string {
    if (!sec || sec <= 0) return '';
    const h = Math.floor(sec / 3600);
    const m = Math.floor((sec % 3600) / 60);
    const s = sec % 60;
    const pad = (x: number) => String(x).padStart(2, '0');
    return h ? `${h}:${pad(m)}:${pad(s)}` : `${m}:${pad(s)}`;
}