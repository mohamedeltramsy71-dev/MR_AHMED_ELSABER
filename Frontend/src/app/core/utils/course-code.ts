/** الكود بيتخزّن 8 أحرف من غير شرطة، وبيتعرض XXXX-XXXX */
export function formatCode(code: string | null | undefined): string {
    const c = (code ?? '').toUpperCase().replace(/[^A-Z0-9]/g, '');
    return c.length === 8 ? `${c.slice(0, 4)}-${c.slice(4)}` : c;
}