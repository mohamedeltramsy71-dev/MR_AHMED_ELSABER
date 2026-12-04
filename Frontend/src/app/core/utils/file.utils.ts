export function fileSize(bytes: number | null | undefined): string {
    const b = bytes ?? 0;
    if (b < 1024) return `${b} بايت`;
    if (b < 1_048_576) return `${(b / 1024).toFixed(0)} ك.ب`;
    return `${(b / 1_048_576).toFixed(1)} ميجا`;
}

/** بينزّل Blob كملف بدون ما يفتح نافذة */
export function saveBlob(blob: Blob, name: string, type?: string): void {
    const url = URL.createObjectURL(type ? new Blob([blob], { type }) : blob);
    const a = document.createElement('a');
    a.href = url;
    a.download = name;
    document.body.appendChild(a);
    a.click();
    a.remove();
    setTimeout(() => URL.revokeObjectURL(url), 10_000);
}

/** اسم ملف آمن للتحميل */
export function safeName(name: string | null | undefined): string {
    return (name ?? '').replace(/[\\/:*?"<>|]+/g, '_').trim() || 'file';
}