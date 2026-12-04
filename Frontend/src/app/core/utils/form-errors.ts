import { FormGroup } from '@angular/forms';

/** يحط أخطاء التحقق اللي جاية من الباك تحت حقولها، ويرجّع الرسائل اللي مالهاش حقل */
export function applyServerErrors(
    form: FormGroup,
    errors: Record<string, string[]> | null,
): string[] {
    const rest: string[] = [];
    if (!errors) return rest;

    for (const [key, messages] of Object.entries(errors)) {
        const message = messages?.[0];
        if (!message) continue;
        const control = form.get(key.charAt(0).toLowerCase() + key.slice(1));
        if (control && control.enabled) {
            control.setErrors({ server: message });
            control.markAsTouched();
        } else {
            rest.push(message);
        }
    }
    return rest;
}