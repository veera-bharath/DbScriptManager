import { Component, ElementRef, OnDestroy, afterNextRender, effect, inject, input, model } from '@angular/core';
import { sql } from '@codemirror/lang-sql';
import { Compartment, EditorState } from '@codemirror/state';
import { oneDark } from '@codemirror/theme-one-dark';
import { EditorView } from '@codemirror/view';
import { basicSetup } from 'codemirror';
import { ThemeService } from '../core/theme.service';

/** SQL editor (CodeMirror) with syntax highlighting and line numbers. Two-way binds `value`. */
@Component({
  selector: 'app-sql-editor',
  template: '',
  styles: `
    :host { display: block; border: 1px solid var(--mat-sys-outline-variant); border-radius: 8px; overflow: hidden; }
    :host ::ng-deep .cm-editor { height: var(--editor-height, 420px); font-size: 13px; }
    :host ::ng-deep .cm-editor.cm-focused { outline: none; }
  `
})
export class SqlEditor implements OnDestroy {
  readonly value = model('');
  readonly readOnly = input(false);

  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef);
  private readonly theme = inject(ThemeService);
  private readonly themeCompartment = new Compartment();
  private view?: EditorView;

  constructor() {
    afterNextRender(() => this.createEditor());

    effect(() => {
      const extension = this.theme.theme() === 'dark' ? oneDark : [];
      this.view?.dispatch({ effects: this.themeCompartment.reconfigure(extension) });
    });
  }

  ngOnDestroy(): void {
    this.view?.destroy();
  }

  private createEditor(): void {
    this.view = new EditorView({
      parent: this.host.nativeElement,
      state: EditorState.create({
        doc: this.value(),
        extensions: [
          basicSetup,
          sql(),
          EditorState.readOnly.of(this.readOnly()),
          EditorView.editable.of(!this.readOnly()),
          this.themeCompartment.of(this.theme.theme() === 'dark' ? oneDark : []),
          EditorView.updateListener.of((update) => {
            if (update.docChanged) {
              this.value.set(update.state.doc.toString());
            }
          })
        ]
      })
    });
  }
}
