import { DatePipe } from '@angular/common';
import { Component, input } from '@angular/core';
import { MatIconModule } from '@angular/material/icon';
import { MatTooltipModule } from '@angular/material/tooltip';
import { ReleaseStatus } from '../core/api/api-types';

/** "Draft" or "Completed" badge; completed shows who completed it and when. */
@Component({
  selector: 'app-release-status-chip',
  imports: [MatIconModule, MatTooltipModule, DatePipe],
  template: `
    @if (status() === 'Completed') {
      <span class="chip completed" [matTooltip]="'Completed by ' + completedBy() + ' on ' + (completedAt() | date: 'medium')">
        <mat-icon inline>lock</mat-icon>Completed
      </span>
    } @else {
      <span class="chip draft">Draft</span>
    }
  `,
  styles: `
    .chip { display: inline-flex; align-items: center; gap: 4px; padding: 2px 10px; border-radius: 999px; font-size: 12px; font-weight: 500; }
    .draft { background: var(--mat-sys-secondary-container); color: var(--mat-sys-on-secondary-container); }
    .completed { background: var(--mat-sys-tertiary-container); color: var(--mat-sys-on-tertiary-container); }
  `
})
export class ReleaseStatusChip {
  readonly status = input.required<ReleaseStatus>();
  readonly completedBy = input<string | null | undefined>(null);
  readonly completedAt = input<string | null | undefined>(null);
}
