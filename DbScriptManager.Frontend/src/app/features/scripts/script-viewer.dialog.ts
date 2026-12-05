import { DatePipe } from '@angular/common';
import { Component, inject } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { MAT_DIALOG_DATA, MatDialog, MatDialogModule } from '@angular/material/dialog';
import { MatIconModule } from '@angular/material/icon';
import { firstValueFrom } from 'rxjs';
import { ScriptDetails } from '../../core/api/api-types';
import { NotifyService } from '../../core/notify.service';
import { SqlEditor } from '../../shared/sql-editor';
import { copyText, lineCount } from '../../shared/text-file';

export interface ScriptViewerOptions {
  script: ScriptDetails;
  /** False when the release is completed or the user lacks Update in the project. */
  canEdit: boolean;
  /** False when the release is completed or the user lacks Delete in the project. */
  canDelete: boolean;
}

/** What the user chose in the viewer. */
export type ScriptViewerChoice = 'edit' | 'delete' | 'history' | undefined;

@Component({
  selector: 'app-script-viewer-dialog',
  imports: [MatDialogModule, MatButtonModule, MatIconModule, SqlEditor, DatePipe],
  template: `
    <h2 mat-dialog-title>{{ data.script.sortOrder }}. {{ data.script.name }}</h2>
    <mat-dialog-content class="stack">
      @if (data.script.description) {
        <p class="viewer-description">{{ data.script.description }}</p>
      }
      <app-sql-editor [value]="data.script.content" [readOnly]="true" />
      <div class="editor-meta">
        {{ lines }} lines · {{ data.script.content.length }} characters ·
        last changed by {{ data.script.audit.modifiedBy }} on {{ data.script.audit.modified | date: 'medium' }}
      </div>
    </mat-dialog-content>
    <mat-dialog-actions>
      @if (data.canDelete) {
        <button mat-button class="danger-text" [mat-dialog-close]="'delete'"><mat-icon>delete</mat-icon>Delete</button>
      }
      <span class="spacer"></span>
      <button mat-button [mat-dialog-close]="'history'"><mat-icon>history</mat-icon>History</button>
      <button mat-button (click)="copy()"><mat-icon>content_copy</mat-icon>Copy</button>
      @if (data.canEdit) {
        <button mat-stroked-button [mat-dialog-close]="'edit'"><mat-icon>edit</mat-icon>Edit</button>
      }
      <button mat-flat-button mat-dialog-close>Close</button>
    </mat-dialog-actions>
  `,
  styles: `
    .viewer-description { margin: 0; color: var(--mat-sys-on-surface-variant); }
    .spacer { flex: 1; }
  `
})
export class ScriptViewerDialog {
  protected readonly data = inject<ScriptViewerOptions>(MAT_DIALOG_DATA);
  private readonly notify = inject(NotifyService);
  protected readonly lines = lineCount(this.data.script.content);

  protected copy(): void {
    this.notify.attempt(() => copyText(this.data.script.content), 'Script copied to clipboard.');
  }
}

export function viewScript(dialog: MatDialog, options: ScriptViewerOptions): Promise<ScriptViewerChoice> {
  const ref = dialog.open(ScriptViewerDialog, { data: options, width: '960px', maxWidth: '95vw' });
  return firstValueFrom(ref.afterClosed());
}
