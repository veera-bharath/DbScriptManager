import { Component, ElementRef, OnDestroy, afterRenderEffect, inject, input } from '@angular/core';
import { sql } from '@codemirror/lang-sql';
import { MergeView } from '@codemirror/merge';
import { EditorState, Extension } from '@codemirror/state';
import { oneDark } from '@codemirror/theme-one-dark';
import { EditorView, lineNumbers } from '@codemirror/view';
import { minimalSetup } from 'codemirror';
import { ThemeService } from '../core/theme.service';

/**
 * Read-only side-by-side comparison of two SQL texts: `original` on the left, `changed` on the right.
 * Long unchanged stretches are collapsed.
 */
@Component({
  selector: 'app-sql-diff',
  template: '',
  styles: `
    :host { display: block; border: 1px solid var(--mat-sys-outline-variant); border-radius: 8px; overflow: auto;
      max-height: var(--diff-height, 460px); font-size: 13px; }
    :host ::ng-deep .cm-editor.cm-focused { outline: none; }
  `
})
export class SqlDiff implements OnDestroy {
  readonly original = input.required<string>();
  readonly changed = input.required<string>();

  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef);
  private readonly theme = inject(ThemeService);
  private view?: MergeView;

  constructor() {
    // Rebuilt whenever either text or the theme changes; a comparison is cheap to recreate.
    afterRenderEffect(() => {
      const extensions = this.extensions(this.theme.theme() === 'dark');
      const original = this.original();
      const changed = this.changed();

      this.view?.destroy();
      this.view = new MergeView({
        parent: this.host.nativeElement,
        a: { doc: original, extensions },
        b: { doc: changed, extensions },
        collapseUnchanged: { margin: 3, minSize: 8 }
      });
    });
  }

  ngOnDestroy(): void {
    this.view?.destroy();
  }

  private extensions(dark: boolean): Extension[] {
    return [
      minimalSetup,
      lineNumbers(),
      sql(),
      EditorState.readOnly.of(true),
      EditorView.editable.of(false),
      dark ? oneDark : []
    ];
  }
}
