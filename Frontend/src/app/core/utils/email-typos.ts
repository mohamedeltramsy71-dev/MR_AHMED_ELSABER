const TYPOS: Record<string, string> = {
    'gamil.com': 'gmail.com', 'gmial.com': 'gmail.com', 'gmai.com': 'gmail.com',
    'gmail.con': 'gmail.com', 'gmail.co': 'gmail.com', 'gmail.cm': 'gmail.com',
    'gnail.com': 'gmail.com', 'gmaill.com': 'gmail.com', 'gmal.com': 'gmail.com',
    'hotmial.com': 'hotmail.com', 'hotmai.com': 'hotmail.com', 'hotmail.con': 'hotmail.com',
    'hotnail.com': 'hotmail.com', 'yaho.com': 'yahoo.com', 'yahoo.con': 'yahoo.com',
    'yahooo.com': 'yahoo.com', 'outlok.com': 'outlook.com', 'outlook.con': 'outlook.com',
    'iclod.com': 'icloud.com', 'icloud.con': 'icloud.com',
};

/** لو الدومين فيه غلطة شائعة نرجّع الإيميل مصحَّح، وإلا null */
export function suggestEmail(value: string | null | undefined): string | null {
    const v = (value ?? '').trim();
    const at = v.lastIndexOf('@');
    if (at < 1) return null;
    const fixed = TYPOS[v.slice(at + 1).toLowerCase()];
    return fixed ? `${v.slice(0, at)}@${fixed}` : null;
}