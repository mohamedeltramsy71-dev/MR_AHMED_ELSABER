import { AbstractControl, ValidationErrors } from '@angular/forms';

// من غير الحروف والأرقام الملتبسة (O و0 و I و l و1)
const LETTERS = 'ABCDEFGHJKLMNPQRSTUVWXYZabcdefghijkmnopqrstuvwxyz';
const DIGITS = '23456789';

function randomInt(max: number): number {
    const buf = new Uint32Array(1);
    const limit = Math.floor(0x1_0000_0000 / max) * max; // بدون انحياز
    let x: number;
    do {
        crypto.getRandomValues(buf);
        x = buf[0];
    } while (x >= limit);
    return x % max;
}

/** كلمة مرور عشوائية فيها حرف ورقم على الأقل */
export function generatePassword(length = 12): string {
    const chars = [
        ...Array.from({ length: 2 }, () => DIGITS[randomInt(DIGITS.length)]),
        ...Array.from({ length: length - 2 }, () => LETTERS[randomInt(LETTERS.length)]),
    ];
    for (let i = chars.length - 1; i > 0; i--) {
        const j = randomInt(i + 1);
        [chars[i], chars[j]] = [chars[j], chars[i]];
    }
    return chars.join('');
}

export type RuleState = 'idle' | 'ok' | 'bad';

/** شروط الباك: 8 أحرف على الأقل، حرف إنجليزي، رقم، وحد أقصى 64 */
export function passwordRuleStates(v: string): { label: string; state: RuleState }[] {
    const state = (ok: boolean): RuleState => (!v ? 'idle' : ok ? 'ok' : 'bad');
    return [
        { label: '8 أحرف على الأقل', state: state(v.length >= 8) },
        { label: 'تحتوي على حرف إنجليزي', state: state(/[A-Za-z]/.test(v)) },
        { label: 'تحتوي على رقم', state: state(/\d/.test(v)) },
    ];
}

export function passwordValidator(c: AbstractControl): ValidationErrors | null {
    const v: string = c.value ?? '';
    if (!v) return null; // required بيتكفل بالفاضي
    const ok = v.length >= 8 && v.length <= 64 && /[A-Za-z]/.test(v) && /\d/.test(v);
    return ok ? null : { rules: true };
}