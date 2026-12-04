import { Injectable, signal } from '@angular/core';

export type ToastKind = 'success' | 'error' | 'info';
export interface Toast { id: number; kind: ToastKind; message: string; }

@Injectable({ providedIn: 'root' })
export class ToastService {
    readonly toasts = signal<Toast[]>([]);
    private nextId = 1;

    success(message: string): void { this.show('success', message); }
    info(message: string): void { this.show('info', message); }
    error(message: string): void { this.show('error', message, 6000); }

    dismiss(id: number): void {
        this.toasts.update((list) => list.filter((t) => t.id !== id));
    }

    private show(kind: ToastKind, message: string, ms = 4000): void {
        const id = this.nextId++;
        this.toasts.update((list) => [...list.slice(-2), { id, kind, message }]);
        setTimeout(() => this.dismiss(id), ms);
    }
}