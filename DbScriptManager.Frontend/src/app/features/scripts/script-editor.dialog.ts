import { Component, computed, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MAT_DIALOG_DATA, MatDialog, MatDialogModule, MatDialogRef } from '@angular/material/dialog';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { firstValueFrom } from 'rxjs';
import { ScriptValues } from '../../services/scripts.api';
import { SqlEditor } from '../../shared/sql-editor';
import { lineCount } from '../../shared/text-file';

export interface ScriptEditorOptions {
  title: string;
  initial?: ScriptValues;
}

/** Add or edit a script: name, optional description, and the SQL. */
@Component({
  selector: 'app-script-editor-dialog',
  imports: [MatDialogModule, MatButtonModule, MatFormFieldModule, MatInputModule, ReactiveFormsModule, SqlEditor],
  template: `
    <h2 mat-dialog-title>{{ data.title }}</h2>
    <mat-dialog-content class="stack">
      <form [formGroup]="form" class="stack">
        <mat-form-field>
          <mat-label>Script name</mat-label>
          <input matInput formControlName="name" maxlength="200" />
          @if (form.controls.name.hasError('required')) {
            <mat-error>Name is required.</mat-error>
          }
        </mat-form-field>
        <mat-form-field>
          <mat-label>Description (optional)</mat-label>
          <input matInput formControlName="description" maxlength="2000" />
        </mat-form-field>
      </form>
      <app-sql-editor [(value)]="content" />
      <div class="editor-meta">
        {{ lines() }} lines
        @if (showContentError()) {
          <span class="form-error">SQL content is required.</span>
        }
      </div>
    </mat-dialog-content>
    <mat-dialog-actions align="end">
      <button mat-button mat-dialog-close>Cancel</button>
      <button mat-flat-button (click)="save()">Save</button>
    </mat-dialog-actions>
  `
})
export class ScriptEditorDialog {
  protected readonly data = inject<ScriptEditorOptions>(MAT_DIALOG_DATA);
  private readonly dialogRef = inject(MatDialogRef<ScriptEditorDialog, ScriptValues>);

  protected readonly form = inject(FormBuilder).nonNullable.group({
    name: [this.data.initial?.name ?? '', [Validators.required, Validators.pattern(/\S/)]],
    description: [this.data.initial?.description ?? '']
  });
  protected readonly content = signal(this.data.initial?.content ?? '');
  protected readonly lines = computed(() => lineCount(this.content()));
  protected readonly showContentError = signal(false);

  protected save(): void {
    const hasContent = this.content().trim().length > 0;
    this.showContentError.set(!hasContent);
    if (this.form.invalid || !hasContent) {
      this.form.markAllAsTouched();
      return;
    }
    this.dialogRef.close({ ...this.form.getRawValue(), content: this.content() });
  }
}

/** Resolves with the entered script, or undefined when cancelled. */
export function editScript(dialog: MatDialog, options: ScriptEditorOptions): Promise<ScriptValues | undefined> {
  const ref = dialog.open(ScriptEditorDialog, { data: options, width: '960px', maxWidth: '95vw', disableClose: true });
  return firstValueFrom(ref.afterClosed());
}
