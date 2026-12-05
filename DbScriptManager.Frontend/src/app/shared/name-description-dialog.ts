import { Component, inject } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MAT_DIALOG_DATA, MatDialog, MatDialogModule, MatDialogRef } from '@angular/material/dialog';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { firstValueFrom } from 'rxjs';
import { NameAndDescription } from '../services/projects.api';

export interface NameDescriptionOptions {
  title: string;
  /** e.g. "Project name" or "Database name (e.g. AuthDB)". */
  nameLabel: string;
  initial?: NameAndDescription;
}

/** Create/edit dialog for anything that has just a name and a description (projects, releases, databases). */
@Component({
  selector: 'app-name-description-dialog',
  imports: [MatDialogModule, MatButtonModule, MatFormFieldModule, MatInputModule, ReactiveFormsModule],
  template: `
    <h2 mat-dialog-title>{{ data.title }}</h2>
    <form [formGroup]="form" (ngSubmit)="save()">
      <mat-dialog-content class="stack">
        <mat-form-field>
          <mat-label>{{ data.nameLabel }}</mat-label>
          <input matInput formControlName="name" maxlength="200" cdkFocusInitial />
          @if (form.controls.name.hasError('required')) {
            <mat-error>Name is required.</mat-error>
          }
        </mat-form-field>
        <mat-form-field>
          <mat-label>Description (optional)</mat-label>
          <textarea matInput formControlName="description" rows="3" maxlength="2000"></textarea>
        </mat-form-field>
      </mat-dialog-content>
      <mat-dialog-actions align="end">
        <button mat-button type="button" mat-dialog-close>Cancel</button>
        <button mat-flat-button type="submit">Save</button>
      </mat-dialog-actions>
    </form>
  `
})
export class NameDescriptionDialog {
  protected readonly data = inject<NameDescriptionOptions>(MAT_DIALOG_DATA);
  private readonly dialogRef = inject(MatDialogRef<NameDescriptionDialog, NameAndDescription>);

  protected readonly form = inject(FormBuilder).nonNullable.group({
    name: [this.data.initial?.name ?? '', [Validators.required, Validators.pattern(/\S/)]],
    description: [this.data.initial?.description ?? '']
  });

  protected save(): void {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }
    this.dialogRef.close(this.form.getRawValue());
  }
}

/** Resolves with the entered values, or undefined when cancelled. */
export function askNameAndDescription(
  dialog: MatDialog,
  options: NameDescriptionOptions
): Promise<NameAndDescription | undefined> {
  return firstValueFrom(dialog.open(NameDescriptionDialog, { data: options, width: '520px' }).afterClosed());
}
