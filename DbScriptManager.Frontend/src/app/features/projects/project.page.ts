import { Component, OnInit, computed, inject, input, signal } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { MatDialog } from '@angular/material/dialog';
import { MatIconModule } from '@angular/material/icon';
import { MatTooltipModule } from '@angular/material/tooltip';
import { RouterLink } from '@angular/router';
import { ProjectDetails, ReleaseSummary } from '../../core/api/api-types';
import { NotifyService } from '../../core/notify.service';
import { ProjectsApi } from '../../services/projects.api';
import { ReleasesApi } from '../../services/releases.api';
import { Breadcrumbs, Crumb } from '../../shared/breadcrumbs';
import { confirm } from '../../shared/confirm-dialog';
import { askNameAndDescription } from '../../shared/name-description-dialog';
import { ReleaseStatusChip } from '../../shared/release-status-chip';

/** A project and its releases. */
@Component({
  selector: 'app-project-page',
  imports: [RouterLink, MatButtonModule, MatIconModule, MatTooltipModule, Breadcrumbs, ReleaseStatusChip],
  template: `
    @if (project(); as project) {
      <app-breadcrumbs [items]="crumbs()" />
      <header class="page-header">
        <div>
          <h1>{{ project.name }}</h1>
          @if (project.description) {
            <p class="subtitle">{{ project.description }}</p>
          }
        </div>
        @if (project.access.canCreate) {
          <button mat-flat-button (click)="create()"><mat-icon>add</mat-icon>New release</button>
        }
      </header>

      @if (releases().length === 0) {
        <div class="empty-state">
          <mat-icon>rocket_launch</mat-icon>
          <p>No releases yet. Create one for the next sprint or version.</p>
        </div>
      }

      <ul class="item-list">
        @for (release of releases(); track release.id) {
          <li class="item">
            <a class="item-main" [routerLink]="['/releases', release.id]">
              <mat-icon class="item-icon">rocket_launch</mat-icon>
              <div>
                <div class="item-title">
                  {{ release.name }}
                  <app-release-status-chip [status]="release.status" [completedBy]="release.completedBy" [completedAt]="release.completedAt" />
                </div>
                @if (release.description) {
                  <div class="item-description">{{ release.description }}</div>
                }
                <div class="item-meta">{{ release.databaseCount }} database{{ release.databaseCount === 1 ? '' : 's' }}</div>
              </div>
            </a>
            @if (release.status === 'Draft') {
              <div class="item-actions">
                @if (project.access.canUpdate) {
                  <button mat-icon-button matTooltip="Edit" aria-label="Edit" (click)="edit(release)"><mat-icon>edit</mat-icon></button>
                }
                @if (project.access.canDelete) {
                  <button mat-icon-button matTooltip="Delete" aria-label="Delete" (click)="remove(release)"><mat-icon>delete</mat-icon></button>
                }
              </div>
            }
          </li>
        }
      </ul>
    }
  `
})
export class ProjectPage implements OnInit {
  readonly projectId = input.required<string>();

  private readonly projectsApi = inject(ProjectsApi);
  private readonly releasesApi = inject(ReleasesApi);
  private readonly dialog = inject(MatDialog);
  private readonly notify = inject(NotifyService);

  protected readonly project = signal<ProjectDetails | null>(null);
  protected readonly releases = signal<ReleaseSummary[]>([]);
  protected readonly crumbs = computed<Crumb[]>(() => [
    { label: 'Projects', link: ['/'] },
    { label: this.project()?.name ?? '' }
  ]);

  ngOnInit(): void {
    this.load();
  }

  protected async create(): Promise<void> {
    const values = await askNameAndDescription(this.dialog, { title: 'New release', nameLabel: 'Release name (e.g. 2.4.0 or Sprint 42)' });
    if (values && (await this.notify.attempt(() => this.releasesApi.create(this.projectId(), values), 'Release created.'))) {
      await this.load();
    }
  }

  protected async edit(summary: ReleaseSummary): Promise<void> {
    const values = await askNameAndDescription(this.dialog, {
      title: 'Edit release',
      nameLabel: 'Release name',
      initial: { name: summary.name, description: summary.description }
    });
    const saved = values && (await this.notify.attempt(async () => {
      const release = await this.releasesApi.getById(summary.id);
      await this.releasesApi.update(release, values);
    }, 'Release saved.'));
    if (saved) {
      await this.load();
    }
  }

  protected async remove(release: ReleaseSummary): Promise<void> {
    const confirmed = await confirm(this.dialog, {
      title: 'Delete release?',
      message: `"${release.name}" and all its databases and scripts will be deleted.`,
      confirmLabel: 'Delete',
      destructive: true
    });
    if (confirmed && (await this.notify.attempt(() => this.releasesApi.delete(release.id), 'Release deleted.'))) {
      await this.load();
    }
  }

  private async load(): Promise<void> {
    await this.notify.attempt(async () => {
      const [project, releases] = await Promise.all([
        this.projectsApi.getById(this.projectId()),
        this.releasesApi.getByProject(this.projectId())
      ]);
      this.project.set(project);
      this.releases.set(releases);
    });
  }
}
