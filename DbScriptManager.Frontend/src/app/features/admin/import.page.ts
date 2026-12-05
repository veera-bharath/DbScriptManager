import { Component, inject, signal } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatIconModule } from '@angular/material/icon';
import { ImportResult, LegacyBackupRequest } from '../../core/api/api-types';
import { ApiError } from '../../core/api/api-client';
import { NotifyService } from '../../core/notify.service';
import { AdminApi } from '../../services/admin.api';
import { Breadcrumbs } from '../../shared/breadcrumbs';

/** Imports a JSON backup exported from the original browser-only app. */
@Component({
  selector: 'app-import-page',
  imports: [MatButtonModule, MatCardModule, MatIconModule, Breadcrumbs],
  template: `
    <app-breadcrumbs [items]="[{ label: 'Projects', link: ['/'] }, { label: 'Import old backup' }]" />
    <header class="page-header">
      <div>
        <h1>Import old backup</h1>
        <p class="subtitle">
          Bring in data from the original browser app (Backup &amp; Restore → Export).
          Everything is added; nothing existing is changed. Projects whose name already exists are skipped.
        </p>
      </div>
    </header>

    <mat-card>
      <mat-card-content class="stack">
        <input #fileInput type="file" accept=".json,application/json" hidden (change)="import(fileInput)" />
        <div>
          <button mat-flat-button (click)="fileInput.click()" [disabled]="busy()">
            <mat-icon>upload_file</mat-icon>Choose backup file…
          </button>
        </div>
        @if (result(); as result) {
          <div class="import-result">
            <p>
              Imported {{ result.projects }} project(s), {{ result.releases }} release(s),
              {{ result.databases }} database(s) and {{ result.scripts }} script(s).
            </p>
            @if (result.skippedProjects.length > 0) {
              <p>Skipped because the name already exists: {{ result.skippedProjects.join(', ') }}</p>
            }
          </div>
        }
      </mat-card-content>
    </mat-card>
  `
})
export class ImportPage {
  private readonly adminApi = inject(AdminApi);
  private readonly notify = inject(NotifyService);

  protected readonly busy = signal(false);
  protected readonly result = signal<ImportResult | null>(null);

  protected async import(input: HTMLInputElement): Promise<void> {
    const file = input.files?.[0];
    input.value = '';
    if (!file) {
      return;
    }

    const backup = await readBackup(file);
    if (!backup) {
      this.notify.error(new ApiError('That file is not a valid JSON backup.', 400));
      return;
    }

    this.busy.set(true);
    await this.notify.attempt(async () => this.result.set(await this.adminApi.importLegacyBackup(backup)), 'Import finished.');
    this.busy.set(false);
  }
}

async function readBackup(file: File): Promise<LegacyBackupRequest | null> {
  try {
    return JSON.parse(await file.text()) as LegacyBackupRequest;
  } catch {
    return null;
  }
}
