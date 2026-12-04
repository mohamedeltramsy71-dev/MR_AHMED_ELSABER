import { ChangeDetectionStrategy, Component, output } from '@angular/core';
import { Dialog } from 'primeng/dialog';
import { EnrollResultDto } from '../../core/api/models';
import { JoinCodeFormComponent } from './join-code-form.component';

@Component({
    selector: 'app-join-code-dialog',
    imports: [Dialog, JoinCodeFormComponent],
    changeDetection: ChangeDetectionStrategy.OnPush,
    template: `
    <p-dialog
      header="الانضمام لكورس بالكود"
      [visible]="true" (visibleChange)="$event || closed.emit()"
      [modal]="true" [draggable]="false" [resizable]="false"
      [style]="{ width: '460px' }" [breakpoints]="{ '640px': '94vw' }" appendTo="body"
    >
      <div class="top">
        <span class="top__icon"><i class="pi pi-key"></i></span>
        <p>اكتب كود الكورس اللي استلمته من المدرس.</p>
      </div>
      <app-join-code-form (joined)="joined.emit($event); closed.emit()" />
    </p-dialog>
  `,
    styles: `
    .top { display: flex; align-items: center; gap: var(--space-3); margin-bottom: var(--space-4); }
    .top p { margin: 0; color: var(--gray-600); }
    .top__icon { display: grid; place-items: center; flex-shrink: 0; width: 48px; height: 48px; border-radius: var(--radius-md); background: var(--primary-100); color: var(--primary-700); font-size: 1.25rem; }
  `,
})
export class JoinCodeDialogComponent {
    readonly closed = output<void>();
    readonly joined = output<EnrollResultDto>();
}