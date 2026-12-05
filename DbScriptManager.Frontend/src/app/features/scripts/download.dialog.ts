import { Component, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MAT_DIALOG_DATA, MatDialog, MatDialogModule, MatDialogRef } from '@angular/material/dialog';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { firstValueFrom } from 'rxjs';

export interface DownloadOptions {
  projectName: string;
  releaseName: string;
  databaseName: string;
}

export interface DownloadChoice {
  environment: string;
  fileName: string;
}

/** Same rule as the server: "<project> <release> <database> <environment>.sql", invalid characters replaced. */
export function suggestFileName(options: DownloadOptions, environment: string): string {
  const parts = [options.projectName, options.releaseName, options.databaseName, environment]
    .map((part) => part.trim().replace(/[/\\?%*:|"<>]/g, '_'))
    .filter((part) => part.length > 0);
  return `${parts.join(' ') || 'scripts'}.sql`;
}

/** Asks for an optional environment (DEV, QA, PROD…) and the file name, suggesting the standard name. */
@Component({
  selector: 'app-download-dialog',
  imports: [MatDialogModule, MatButtonModule, MatFormFieldModule, MatInputModule, FormsModule],
  template: `
    <h2 mat-dialog-title>Download script file</h2>
    <mat-dialog-content class="stack">
      <mat-form-field>
        <mat-label>Environment (optional)</mat-label>
        <input matInput [ngModel]="environment()" (ngModelChange)="onEnvironmentChange($event)" placeholder="DEV, QA, PROD" maxlength="50" />
      </mat-form-field>
      <mat-form-field>
        <mat-label>File name</mat-label>
        <input matInput [ngModel]="fileName()" (ngModelChange)="onFileNameChange($event)" />
      </mat-form-field>
    </mat-dialog-content>
    <mat-dialog-actions align="end">
      <button mat-button mat-dialog-close>Cancel</button>
      <button mat-flat-button (click)="download()">Download</button>
    </mat-dialog-actions>
  `
})
export class DownloadDialog {
  private readonly data = inject<DownloadOptions>(MAT_DIALOG_DATA);
  private readonly dialogRef = inject(MatDialogRef<DownloadDialog, DownloadChoice>);
  private fileNameEdited = false;

  protected readonly environment = signal('');
  protected readonly fileName = signal(suggestFileName(this.data, ''));

  protected onEnvironmentChange(environment: string): void {
    this.environment.set(environment);
    if (!this.fileNameEdited) {
      this.fileName.set(suggestFileName(this.data, environment));
    }
  }

  protected onFileNameChange(fileName: string): void {
    this.fileNameEdited = true;
    this.fileName.set(fileName);
  }

  protected download(): void {
    const name = this.fileName().trim() || suggestFileName(this.data, this.environment());
    this.dialogRef.close({ environment: this.environment().trim(), fileName: name.endsWith('.sql') ? name : `${name}.sql` });
  }
}

export function askDownload(dialog: MatDialog, options: DownloadOptions): Promise<DownloadChoice | undefined> {
  return firstValueFrom(dialog.open(DownloadDialog, { data: options, width: '480px' }).afterClosed());
}
