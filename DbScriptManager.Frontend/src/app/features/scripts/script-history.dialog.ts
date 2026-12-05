import { DatePipe } from '@angular/common';
import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { MatButtonToggleModule } from '@angular/material/button-toggle';
import { MAT_DIALOG_DATA, MatDialog, MatDialogModule, MatDialogRef } from '@angular/material/dialog';
import { MatIconModule } from '@angular/material/icon';
import { firstValueFrom } from 'rxjs';
import { ScriptDetails, ScriptRevision, ScriptRevisionDetails } from '../../core/api/api-types';
import { NotifyService } from '../../core/notify.service';
import { ScriptsApi } from '../../services/scripts.api';
import { changeSourceLabel } from '../../shared/change-source';
import { confirm } from '../../shared/confirm-dialog';
import { SqlDiff } from '../../shared/sql-diff';

export interface ScriptHistoryOptions {
  script: ScriptDetails;
  /** False when the release is completed: restoring is hidden. */
  editable: boolean;
}

type CompareWith = 'previous' | 'current';

/** One side of the comparison. */
interface Side {
  label: string;
  name: string;
  description: string;
  content: string;
}

const emptySide: Side = { label: 'Nothing (the script was created here)', name: '', description: '', content: '' };

/** Saved versions of a script: pick one to see what it changed or how it differs from today's script, and restore it. */
@Component({
  selector: 'app-script-history-dialog',
  imports: [MatDialogModule, MatButtonModule, MatButtonToggleModule, MatIconModule, DatePipe, SqlDiff],
  template: `
    <h2 mat-dialog-title>History · {{ data.script.name }}</h2>
    <mat-dialog-content class="history">
      <nav class="revisions" aria-label="Versions">
        @for (revision of revisions(); track revision.revisionNumber) {
          <button class="revision" [class.selected]="revision.revisionNumber === selected()" (click)="select(revision.revisionNumber)">
            <span class="revision-title">
              Revision {{ revision.revisionNumber }}
              @if ($first) {
                <span class="tag">current</span>
              }
            </span>
            <span class="revision-meta">{{ revision.changedBy }} · {{ sourceLabel(revision) }}</span>
            <span class="revision-meta">{{ revision.changedAt | date: 'medium' }}</span>
            @if (revision.restoredFromRevision) {
              <span class="revision-meta"><mat-icon inline>history</mat-icon> Restored revision {{ revision.restoredFromRevision }}</span>
            }
          </button>
        }
      </nav>

      <section class="comparison">
        <mat-button-toggle-group [value]="compareWith()" (change)="compareWith.set($event.value)" aria-label="Compare with" hideSingleSelectionIndicator>
          <mat-button-toggle value="previous">What this version changed</mat-button-toggle>
          <mat-button-toggle value="current">Compared with the current script</mat-button-toggle>
        </mat-button-toggle-group>

        @if (comparison(); as sides) {
          <div class="side-labels">
            <span>{{ sides.left.label }}</span>
            <span>{{ sides.right.label }}</span>
          </div>
          @if (sides.left.name !== sides.right.name && sides.left.label !== emptyLabel) {
            <p class="field-change">Name: <del>{{ sides.left.name }}</del> → <ins>{{ sides.right.name }}</ins></p>
          }
          @if (sides.left.description !== sides.right.description && sides.left.label !== emptyLabel) {
            <p class="field-change">Description changed: <del>{{ sides.left.description || '(none)' }}</del> → <ins>{{ sides.right.description || '(none)' }}</ins></p>
          }
          @if (sides.left.content === sides.right.content) {
            <p class="same">The SQL is identical.</p>
          }
          <app-sql-diff [original]="sides.left.content" [changed]="sides.right.content" />
        } @else {
          <p class="same">Loading…</p>
        }
      </section>
    </mat-dialog-content>
    <mat-dialog-actions>
      @if (data.editable && selected() !== null) {
        <button mat-stroked-button (click)="restore()" [disabled]="selectedIsCurrent()">
          <mat-icon>restore</mat-icon>Restore revision {{ selected() }}
        </button>
      }
      <span class="spacer"></span>
      <button mat-flat-button mat-dialog-close>Close</button>
    </mat-dialog-actions>
  `,
  styles: `
    .history { display: grid; grid-template-columns: 240px 1fr; gap: 16px; min-height: 420px; }
    .revisions { display: flex; flex-direction: column; gap: 6px; overflow-y: auto; max-height: 560px; padding-right: 4px; }
    .revision { display: flex; flex-direction: column; align-items: flex-start; gap: 2px; text-align: left; padding: 10px 12px;
      border-radius: 10px; border: 1px solid var(--mat-sys-outline-variant); background: var(--mat-sys-surface-container);
      color: inherit; font: inherit; cursor: pointer; }
    .revision:hover { background: var(--mat-sys-surface-container-high); }
    .revision.selected { border-color: var(--mat-sys-primary); background: var(--mat-sys-primary-container);
      color: var(--mat-sys-on-primary-container); }
    .revision-title { font: var(--mat-sys-title-small); display: flex; gap: 8px; align-items: center; }
    .revision-meta { font-size: 12px; opacity: 0.85; display: flex; align-items: center; gap: 4px; }
    .tag { font-size: 11px; padding: 0 8px; border-radius: 999px; background: var(--mat-sys-tertiary-container);
      color: var(--mat-sys-on-tertiary-container); }
    .comparison { display: flex; flex-direction: column; gap: 10px; min-width: 0; }
    .side-labels { display: grid; grid-template-columns: 1fr 1fr; font-size: 12px; font-weight: 600;
      color: var(--mat-sys-on-surface-variant); }
    .field-change, .same { margin: 0; font-size: 13px; color: var(--mat-sys-on-surface-variant); }
    del { color: var(--mat-sys-error); }
    ins { text-decoration: none; color: var(--mat-sys-primary); }
    .spacer { flex: 1; }
    @media (max-width: 760px) { .history { grid-template-columns: 1fr; } .revisions { max-height: 200px; } }
  `
})
export class ScriptHistoryDialog implements OnInit {
  protected readonly data = inject<ScriptHistoryOptions>(MAT_DIALOG_DATA);
  private readonly dialogRef = inject<MatDialogRef<ScriptHistoryDialog, ScriptDetails>>(MatDialogRef);
  private readonly dialog = inject(MatDialog);
  private readonly scriptsApi = inject(ScriptsApi);
  private readonly notify = inject(NotifyService);

  protected readonly emptyLabel = emptySide.label;
  protected readonly revisions = signal<ScriptRevision[]>([]);
  protected readonly selected = signal<number | null>(null);
  protected readonly compareWith = signal<CompareWith>('previous');
  private readonly loaded = signal<ReadonlyMap<number, ScriptRevisionDetails>>(new Map());

  protected readonly comparison = computed(() => {
    const number = this.selected();
    const revision = number === null ? undefined : this.loaded().get(number);
    if (!revision) {
      return null;
    }

    if (this.compareWith() === 'current') {
      return { left: this.revisionSide(revision), right: this.currentSide() };
    }

    const previous = this.loaded().get(revision.revisionNumber - 1);
    if (revision.revisionNumber > 1 && !previous) {
      return null;
    }
    return { left: previous ? this.revisionSide(previous) : emptySide, right: this.revisionSide(revision) };
  });

  protected readonly selectedIsCurrent = computed(() => {
    const number = this.selected();
    const revision = number === null ? undefined : this.loaded().get(number);
    const current = this.data.script;
    return !revision || (revision.name === current.name && revision.description === current.description && revision.content === current.content);
  });

  async ngOnInit(): Promise<void> {
    const loaded = await this.notify.attempt(async () => this.revisions.set(await this.scriptsApi.getHistory(this.data.script.id)));
    const newest = this.revisions()[0];
    if (loaded && newest) {
      await this.select(newest.revisionNumber);
    }
  }

  protected sourceLabel(revision: ScriptRevision): string {
    return changeSourceLabel(revision.changeSource);
  }

  protected async select(revisionNumber: number): Promise<void> {
    this.selected.set(revisionNumber);
    const needed = [revisionNumber, revisionNumber - 1].filter((n) => n >= 1 && !this.loaded().has(n));
    await this.notify.attempt(async () => {
      const fetched = await Promise.all(needed.map((n) => this.scriptsApi.getRevision(this.data.script.id, n)));
      const next = new Map(this.loaded());
      fetched.forEach((revision) => next.set(revision.revisionNumber, revision));
      this.loaded.set(next);
    });
  }

  protected async restore(): Promise<void> {
    const revisionNumber = this.selected()!;
    const confirmed = await confirm(this.dialog, {
      title: `Restore revision ${revisionNumber}?`,
      message: 'The script gets this version\'s name, description and SQL. Nothing is lost: the restore is saved as a new version.',
      confirmLabel: 'Restore'
    });
    if (!confirmed) {
      return;
    }

    try {
      const restored = await this.scriptsApi.restoreRevision(this.data.script, revisionNumber);
      this.notify.success(`Revision ${revisionNumber} restored.`);
      this.dialogRef.close(restored);
    } catch (error) {
      this.notify.error(error);
    }
  }

  private revisionSide(revision: ScriptRevisionDetails): Side {
    return { label: `Revision ${revision.revisionNumber}`, name: revision.name, description: revision.description, content: revision.content };
  }

  private currentSide(): Side {
    const script = this.data.script;
    return { label: 'Current script', name: script.name, description: script.description, content: script.content };
  }
}

/** Opens the history; resolves with the updated script when a version was restored. */
export function showScriptHistory(dialog: MatDialog, options: ScriptHistoryOptions): Promise<ScriptDetails | undefined> {
  const ref = dialog.open(ScriptHistoryDialog, { data: options, width: '1200px', maxWidth: '96vw' });
  return firstValueFrom(ref.afterClosed());
}
