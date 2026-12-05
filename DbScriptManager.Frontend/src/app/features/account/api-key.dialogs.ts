import { Component, inject } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MAT_DIALOG_DATA, MatDialog, MatDialogModule, MatDialogRef } from '@angular/material/dialog';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatIconModule } from '@angular/material/icon';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { firstValueFrom } from 'rxjs';
import { NotifyService } from '../../core/notify.service';
import { copyText } from '../../shared/text-file';

export interface NewApiKey {
  name: string;
  expiresInDays: number | null;
}

const expiryChoices: { days: number | null; label: string }[] = [
  { days: 30, label: '30 days' },
  { days: 90, label: '90 days' },
  { days: 365, label: '1 year' },
  { days: null, label: 'Never' }
];

@Component({
  selector: 'app-new-api-key-dialog',
  imports: [MatDialogModule, MatButtonModule, MatFormFieldModule, MatInputModule, MatSelectModule, ReactiveFormsModule],
  template: `
    <h2 mat-dialog-title>New API key</h2>
    <form [formGroup]="form" (ngSubmit)="create()">
      <mat-dialog-content class="stack">
        <mat-form-field>
          <mat-label>What is it for?</mat-label>
          <input matInput formControlName="name" maxlength="100" placeholder="Claude Code – laptop" />
        </mat-form-field>
        <mat-form-field>
          <mat-label>Expires after</mat-label>
          <mat-select formControlName="expiresInDays">
            @for (choice of expiryChoices; track choice.label) {
              <mat-option [value]="choice.days">{{ choice.label }}</mat-option>
            }
          </mat-select>
        </mat-form-field>
      </mat-dialog-content>
      <mat-dialog-actions align="end">
        <button mat-button type="button" mat-dialog-close>Cancel</button>
        <button mat-flat-button type="submit">Create key</button>
      </mat-dialog-actions>
    </form>
  `
})
export class NewApiKeyDialog {
  private readonly dialogRef = inject(MatDialogRef<NewApiKeyDialog, NewApiKey>);
  protected readonly expiryChoices = expiryChoices;
  protected readonly form = inject(FormBuilder).nonNullable.group({
    name: ['', [Validators.required, Validators.pattern(/\S/)]],
    expiresInDays: [90 as number | null]
  });

  protected create(): void {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }
    this.dialogRef.close(this.form.getRawValue());
  }
}

/** Shows a new key once, with the command that connects Claude Code to this server. */
@Component({
  selector: 'app-created-api-key-dialog',
  imports: [MatDialogModule, MatButtonModule, MatIconModule],
  template: `
    <h2 mat-dialog-title>Copy your key now</h2>
    <mat-dialog-content class="stack">
      <p class="notice"><mat-icon inline>warning</mat-icon> This is the only time the key is shown. Store it like a password.</p>
      <div class="secret-row">
        <code class="secret">{{ key }}</code>
        <button mat-stroked-button (click)="copy(key, 'Key copied.')"><mat-icon>content_copy</mat-icon>Copy</button>
      </div>
      <p>Connect Claude Code to this server:</p>
      <div class="secret-row">
        <code class="secret">{{ claudeCommand }}</code>
        <button mat-stroked-button (click)="copy(claudeCommand, 'Command copied.')"><mat-icon>content_copy</mat-icon>Copy</button>
      </div>
      <p class="hint">Other MCP clients: use the Streamable HTTP URL <code>{{ mcpUrl }}</code> with the header <code>X-Api-Key</code>.</p>
    </mat-dialog-content>
    <mat-dialog-actions align="end">
      <button mat-flat-button mat-dialog-close>Done</button>
    </mat-dialog-actions>
  `,
  styles: `
    .secret-row { display: flex; gap: 8px; align-items: center; }
    .secret { flex: 1; padding: 10px 12px; border-radius: 8px; background: var(--mat-sys-surface-container-high);
      font-size: 13px; word-break: break-all; user-select: all; }
    .hint { font-size: 13px; color: var(--mat-sys-on-surface-variant); margin: 0; }
  `
})
export class CreatedApiKeyDialog {
  private readonly notify = inject(NotifyService);
  protected readonly key = inject<string>(MAT_DIALOG_DATA);
  protected readonly mcpUrl = `${window.location.origin}/mcp`;
  protected readonly claudeCommand = `claude mcp add --transport http dbscripts ${this.mcpUrl} --header "X-Api-Key: ${this.key}"`;

  protected copy(text: string, message: string): void {
    this.notify.attempt(() => copyText(text), message);
  }
}

export function askNewApiKey(dialog: MatDialog): Promise<NewApiKey | undefined> {
  return firstValueFrom(dialog.open(NewApiKeyDialog, { width: '480px' }).afterClosed());
}

export function showCreatedApiKey(dialog: MatDialog, key: string): Promise<unknown> {
  return firstValueFrom(
    dialog.open(CreatedApiKeyDialog, { data: key, width: '720px', maxWidth: '95vw', disableClose: true }).afterClosed()
  );
}
