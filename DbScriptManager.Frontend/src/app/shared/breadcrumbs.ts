import { Component, input } from '@angular/core';
import { RouterLink } from '@angular/router';

export interface Crumb {
  label: string;
  /** Omitted for the current page. */
  link?: string[];
}

@Component({
  selector: 'app-breadcrumbs',
  imports: [RouterLink],
  template: `
    <nav class="crumbs" aria-label="Breadcrumb">
      @for (crumb of items(); track $index; let last = $last) {
        @if (crumb.link && !last) {
          <a [routerLink]="crumb.link">{{ crumb.label }}</a>
          <span class="sep" aria-hidden="true">/</span>
        } @else {
          <span aria-current="page">{{ crumb.label }}</span>
        }
      }
    </nav>
  `,
  styles: `
    .crumbs { display: flex; flex-wrap: wrap; gap: 6px; align-items: center; font-size: 14px; color: var(--mat-sys-on-surface-variant); }
    a { color: var(--mat-sys-primary); text-decoration: none; }
    a:hover { text-decoration: underline; }
    .sep { opacity: 0.6; }
  `
})
export class Breadcrumbs {
  readonly items = input.required<Crumb[]>();
}
