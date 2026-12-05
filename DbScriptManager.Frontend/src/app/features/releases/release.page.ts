import { Component, OnInit, computed, inject, input, signal } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { MatDialog } from '@angular/material/dialog';
import { MatIconModule } from '@angular/material/icon';
import { MatTooltipModule } from '@angular/material/tooltip';
import { Router, RouterLink } from '@angular/router';
import { DatabaseSummary, ReleaseDetails } from '../../core/api/api-types';
import { AuthService } from '../../core/auth/auth.service';
import { NotifyService } from '../../core/notify.service';
import { DatabasesApi } from '../../services/databases.api';
import { ReleasesApi } from '../../services/releases.api';
import { Breadcrumbs, Crumb } from '../../shared/breadcrumbs';
import { confirm } from '../../shared/confirm-dialog';
import { askNameAndDescription } from '../../shared/name-description-dialog';
import { ReleaseStatusChip } from '../../shared/release-status-chip';

/** A release and its target databases. ReleaseManagers and Admins can complete or reopen it. */
@Component({
  selector: 'app-release-page',
  imports: [RouterLink, MatButtonModule, MatIconModule, MatTooltipModule, Breadcrumbs, ReleaseStatusChip],
  template: `
    @if (release(); as release) {
      <app-breadcrumbs [items]="crumbs()" />
      <header class="page-header">
        <div>
          <h1>
            {{ release.name }}
            <app-release-status-chip [status]="release.status" [completedBy]="release.completedBy" [completedAt]="release.completedAt" />
          </h1>
          @if (release.description) {
            <p class="subtitle">{{ release.description }}</p>
          }
        </div>
        <div class="header-actions">
          @if (auth.canManageReleases() && release.access.canUpdate) {
            @if (isCompleted()) {
              <button mat-stroked-button (click)="reopen()"><mat-icon>lock_open</mat-icon>Reopen</button>
            } @else {
              <button mat-stroked-button (click)="complete()"><mat-icon>task_alt</mat-icon>Complete</button>
            }
          }
          @if (!isCompleted() && release.access.canCreate) {
            <button mat-flat-button (click)="create()"><mat-icon>add</mat-icon>New database</button>
          }
        </div>
      </header>

      @if (isCompleted()) {
        <p class="notice"><mat-icon inline>lock</mat-icon> This release is completed. Its scripts can be viewed, copied and downloaded, but not changed.</p>
      }

      @if (databases().length === 0) {
        <div class="empty-state">
          <mat-icon>database</mat-icon>
          <p>No databases yet. Add one for each database this release changes (e.g. AuthDB).</p>
        </div>
      }

      <ul class="item-list">
        @for (database of databases(); track database.id) {
          <li class="item">
            <a class="item-main" [routerLink]="['/databases', database.id]">
              <mat-icon class="item-icon">database</mat-icon>
              <div>
                <div class="item-title">{{ database.name }}</div>
                @if (database.description) {
                  <div class="item-description">{{ database.description }}</div>
                }
                <div class="item-meta">{{ database.scriptCount }} script{{ database.scriptCount === 1 ? '' : 's' }}</div>
              </div>
            </a>
            @if (!isCompleted()) {
              <div class="item-actions">
                @if (release.access.canUpdate) {
                  <button mat-icon-button matTooltip="Edit" aria-label="Edit" (click)="edit(database)"><mat-icon>edit</mat-icon></button>
                }
                @if (release.access.canDelete) {
                  <button mat-icon-button matTooltip="Delete" aria-label="Delete" (click)="remove(database)"><mat-icon>delete</mat-icon></button>
                }
              </div>
            }
          </li>
        }
      </ul>
    }
  `
})
export class ReleasePage implements OnInit {
  readonly releaseId = input.required<string>();

  protected readonly auth = inject(AuthService);
  private readonly releasesApi = inject(ReleasesApi);
  private readonly databasesApi = inject(DatabasesApi);
  private readonly dialog = inject(MatDialog);
  private readonly notify = inject(NotifyService);
  private readonly router = inject(Router);

  protected readonly release = signal<ReleaseDetails | null>(null);
  protected readonly databases = signal<DatabaseSummary[]>([]);
  protected readonly isCompleted = computed(() => this.release()?.status === 'Completed');
  protected readonly crumbs = computed<Crumb[]>(() => {
    const release = this.release();
    return [
      { label: 'Projects', link: ['/'] },
      { label: release?.projectName ?? '', link: ['/projects', release?.projectId ?? ''] },
      { label: release?.name ?? '' }
    ];
  });

  ngOnInit(): void {
    this.load();
  }

  protected async complete(): Promise<void> {
    const confirmed = await confirm(this.dialog, {
      title: 'Complete release?',
      message: 'Scripts in this release can no longer be changed until someone with permission reopens it.',
      confirmLabel: 'Complete'
    });
    if (confirmed) {
      await this.notify.attempt(async () => this.release.set(await this.releasesApi.complete(this.releaseId())), 'Release completed.');
    }
  }

  protected async reopen(): Promise<void> {
    const confirmed = await confirm(this.dialog, {
      title: 'Reopen release?',
      message: 'Its databases and scripts become editable again.',
      confirmLabel: 'Reopen'
    });
    if (confirmed) {
      await this.notify.attempt(async () => this.release.set(await this.releasesApi.reopen(this.releaseId())), 'Release reopened.');
    }
  }

  protected async create(): Promise<void> {
    const values = await askNameAndDescription(this.dialog, { title: 'New database', nameLabel: 'Database name (e.g. AuthDB)' });
    const created = values && (await this.notify.attempt(() => this.databasesApi.create(this.releaseId(), values), 'Database added.'));
    if (created) {
      await this.load();
    }
  }

  protected async edit(summary: DatabaseSummary): Promise<void> {
    const values = await askNameAndDescription(this.dialog, {
      title: 'Edit database',
      nameLabel: 'Database name',
      initial: { name: summary.name, description: summary.description }
    });
    const saved = values && (await this.notify.attempt(async () => {
      const database = await this.databasesApi.getById(summary.id);
      await this.databasesApi.update(database, values);
    }, 'Database saved.'));
    if (saved) {
      await this.load();
    }
  }

  protected async remove(database: DatabaseSummary): Promise<void> {
    const confirmed = await confirm(this.dialog, {
      title: 'Delete database?',
      message: `"${database.name}" and its ${database.scriptCount} script(s) will be deleted.`,
      confirmLabel: 'Delete',
      destructive: true
    });
    if (confirmed && (await this.notify.attempt(() => this.databasesApi.delete(database.id), 'Database deleted.'))) {
      await this.load();
    }
  }

  private async load(): Promise<void> {
    const loaded = await this.notify.attempt(async () => {
      const [release, databases] = await Promise.all([
        this.releasesApi.getById(this.releaseId()),
        this.databasesApi.getByRelease(this.releaseId())
      ]);
      this.release.set(release);
      this.databases.set(databases);
    });
    if (!loaded && !this.release()) {
      await this.router.navigate(['/']);
    }
  }
}
