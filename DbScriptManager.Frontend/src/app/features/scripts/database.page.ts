import { CdkDragDrop, DragDropModule, moveItemInArray } from '@angular/cdk/drag-drop';
import { Component, OnInit, computed, inject, input, signal } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { MatDialog } from '@angular/material/dialog';
import { MatIconModule } from '@angular/material/icon';
import { MatTooltipModule } from '@angular/material/tooltip';
import { DatabaseDetails, ScriptDetails, ScriptSummary } from '../../core/api/api-types';
import { NotifyService } from '../../core/notify.service';
import { DatabasesApi } from '../../services/databases.api';
import { ScriptsApi } from '../../services/scripts.api';
import { Breadcrumbs, Crumb } from '../../shared/breadcrumbs';
import { confirm } from '../../shared/confirm-dialog';
import { ReleaseStatusChip } from '../../shared/release-status-chip';
import { copyText, downloadText } from '../../shared/text-file';
import { askDownload } from './download.dialog';
import { editScript } from './script-editor.dialog';
import { showScriptHistory } from './script-history.dialog';
import { viewScript } from './script-viewer.dialog';

/** The scripts of one target database, in execution order. Drag to reorder; click to view. */
@Component({
  selector: 'app-database-page',
  imports: [DragDropModule, MatButtonModule, MatIconModule, MatTooltipModule, Breadcrumbs, ReleaseStatusChip],
  template: `
    @if (database(); as database) {
      <app-breadcrumbs [items]="crumbs()" />
      <header class="page-header">
        <div>
          <h1>
            {{ database.name }}
            @if (!isDraft()) {
              <app-release-status-chip status="Completed" />
            }
          </h1>
          @if (database.description) {
            <p class="subtitle">{{ database.description }}</p>
          }
        </div>
        <div class="header-actions">
          <button mat-stroked-button (click)="copyAll()" [disabled]="scripts().length === 0">
            <mat-icon>content_copy</mat-icon>Copy all
          </button>
          <button mat-stroked-button (click)="download()" [disabled]="scripts().length === 0">
            <mat-icon>download</mat-icon>Download
          </button>
          @if (canCreate()) {
            <button mat-flat-button (click)="create()"><mat-icon>add</mat-icon>New script</button>
          }
        </div>
      </header>

      @if (scripts().length === 0) {
        <div class="empty-state">
          <mat-icon>description</mat-icon>
          <p>No scripts yet.</p>
        </div>
      }

      <ul class="item-list" cdkDropList [cdkDropListDisabled]="!canUpdate()" (cdkDropListDropped)="reorder($event)">
        @for (script of scripts(); track script.id) {
          <li class="item script-item" cdkDrag cdkDragLockAxis="y">
            @if (canUpdate()) {
              <mat-icon class="drag-handle" cdkDragHandle matTooltip="Drag to reorder">drag_indicator</mat-icon>
            }
            <button class="item-main as-button" (click)="open(script)">
              <span class="order">{{ script.sortOrder }}</span>
              <div>
                <div class="item-title">{{ script.name }}</div>
                @if (script.description) {
                  <div class="item-description">{{ script.description }}</div>
                }
              </div>
            </button>
          </li>
        }
      </ul>
    }
  `,
  styles: `
    .script-item { gap: 4px; }
    .drag-handle { cursor: grab; color: var(--mat-sys-on-surface-variant); padding-left: 8px; }
    .order { min-width: 28px; height: 28px; border-radius: 50%; display: inline-grid; place-items: center;
      background: var(--mat-sys-primary-container); color: var(--mat-sys-on-primary-container); font-size: 13px; font-weight: 600; }
    .cdk-drag-preview { box-shadow: var(--mat-sys-level3); border-radius: 12px; background: var(--mat-sys-surface-container); }
    .cdk-drag-placeholder { opacity: 0.3; }
    .cdk-drop-list-dragging .item:not(.cdk-drag-placeholder) { transition: transform 200ms ease; }
  `
})
export class DatabasePage implements OnInit {
  readonly databaseId = input.required<string>();

  private readonly databasesApi = inject(DatabasesApi);
  private readonly scriptsApi = inject(ScriptsApi);
  private readonly dialog = inject(MatDialog);
  private readonly notify = inject(NotifyService);

  protected readonly database = signal<DatabaseDetails | null>(null);
  protected readonly scripts = signal<ScriptSummary[]>([]);
  /** Completed releases are frozen; in a Draft release the project rights decide. */
  protected readonly isDraft = computed(() => this.database()?.releaseStatus === 'Draft');
  protected readonly canCreate = computed(() => this.isDraft() && !!this.database()?.access.canCreate);
  protected readonly canUpdate = computed(() => this.isDraft() && !!this.database()?.access.canUpdate);
  protected readonly canDelete = computed(() => this.isDraft() && !!this.database()?.access.canDelete);
  protected readonly crumbs = computed<Crumb[]>(() => {
    const database = this.database();
    return [
      { label: 'Projects', link: ['/'] },
      { label: database?.projectName ?? '', link: ['/projects', database?.projectId ?? ''] },
      { label: database?.releaseName ?? '', link: ['/releases', database?.releaseId ?? ''] },
      { label: database?.name ?? '' }
    ];
  });

  ngOnInit(): void {
    this.load();
  }

  protected async create(): Promise<void> {
    const values = await editScript(this.dialog, { title: 'New script' });
    const created = values && (await this.notify.attempt(() => this.scriptsApi.create(this.databaseId(), values), 'Script added.'));
    if (created) {
      await this.loadScripts();
    }
  }

  protected async open(summary: ScriptSummary): Promise<void> {
    let script: ScriptDetails;
    try {
      script = await this.scriptsApi.getById(summary.id);
    } catch (error) {
      this.notify.error(error);
      return;
    }

    const choice = await viewScript(this.dialog, { script, canEdit: this.canUpdate(), canDelete: this.canDelete() });
    if (choice === 'edit') {
      await this.edit(script);
    } else if (choice === 'delete') {
      await this.remove(summary);
    } else if (choice === 'history') {
      await this.showHistory(script);
    }
  }

  protected async reorder(event: CdkDragDrop<ScriptSummary[]>): Promise<void> {
    if (event.previousIndex === event.currentIndex) {
      return;
    }

    const reordered = [...this.scripts()];
    moveItemInArray(reordered, event.previousIndex, event.currentIndex);
    this.scripts.set(reordered.map((script, index) => ({ ...script, sortOrder: index + 1 })));

    const saved = await this.notify.attempt(async () =>
      this.scripts.set(await this.scriptsApi.reorder(this.databaseId(), reordered.map((s) => s.id)))
    );
    if (!saved) {
      await this.loadScripts();
    }
  }

  protected async copyAll(): Promise<void> {
    await this.notify.attempt(async () => {
      const bundle = await this.databasesApi.getBundle(this.databaseId());
      await copyText(bundle.content);
    }, `${this.scripts().length} script(s) copied to clipboard.`);
  }

  protected async download(): Promise<void> {
    const database = this.database()!;
    const choice = await askDownload(this.dialog, {
      projectName: database.projectName,
      releaseName: database.releaseName,
      databaseName: database.name
    });
    if (!choice) {
      return;
    }

    await this.notify.attempt(async () => {
      const bundle = await this.databasesApi.getBundle(this.databaseId(), choice.environment);
      downloadText(choice.fileName, bundle.content);
    });
  }

  private async edit(script: ScriptDetails): Promise<void> {
    const values = await editScript(this.dialog, {
      title: 'Edit script',
      initial: { name: script.name, description: script.description, content: script.content }
    });
    const saved = values && (await this.notify.attempt(() => this.scriptsApi.update(script, values), 'Script saved.'));
    if (saved) {
      await this.loadScripts();
    }
  }

  private async showHistory(script: ScriptDetails): Promise<void> {
    const restored = await showScriptHistory(this.dialog, { script, editable: this.canUpdate() });
    if (restored) {
      await this.loadScripts();
    }
  }

  private async remove(script: ScriptSummary): Promise<void> {
    const confirmed = await confirm(this.dialog, {
      title: 'Delete script?',
      message: `"${script.name}" will be removed and the remaining scripts renumbered.`,
      confirmLabel: 'Delete',
      destructive: true
    });
    if (confirmed && (await this.notify.attempt(() => this.scriptsApi.delete(script.id), 'Script deleted.'))) {
      await this.loadScripts();
    }
  }

  private async load(): Promise<void> {
    await this.notify.attempt(async () => this.database.set(await this.databasesApi.getById(this.databaseId())));
    await this.loadScripts();
  }

  private async loadScripts(): Promise<void> {
    await this.notify.attempt(async () => this.scripts.set(await this.scriptsApi.getByDatabase(this.databaseId())));
  }
}
