export interface NavItem {
    label: string;
    /** اسم أيقونة PrimeIcons بدون البادئة pi- */
    icon: string;
    route: string;
    /** مفتاح العدّاد في badges */
    badge?: string;
    badgeTone?: 'primary' | 'warning' | 'success';
}