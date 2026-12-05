import { Component, OnInit, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatDialog } from '@angular/material/dialog';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatIconModule } from '@angular/material/icon';
import { MatInputModule } from '@angular/material/input';
import { MatTooltipModule } from '@angular/material/tooltip';
import { RouterLink } from '@angular/router';
import { ProjectSummary } from '../../core/api/api-types';
import { NotifyService } from '../../core/notify.service';
import { ProjectsApi } from '../../services/projects.api';
import { confirm } from '../../shared/confirm-dialog';
import { askNameAndDescription } from '../../shared/name-description-dialog';

const searchDelayMs = 250;

@Component({
  selector: 'app-projects-page',
  imports: [RouterLink, FormsModule, MatButtonModule, MatIconModule, MatFormFieldModule, MatInputModule, MatTooltipModule],
  template: `
    <header class="page-header">
      <div>
        <h1>Projects</h1>
        <p class="subtitle">Each project holds its releases; each release its databases and scripts.</p>
      </div>
      <button mat-flat-button (click)="create()"><mat-icon>add</mat-icon>New project</button>
    </header>

    <mat-form-field class="search" subscriptSizing="dynamic">
      <mat-icon matPrefix>search</mat-icon>
      <mat-label>Search projects</mat-label>
      <input matInput [ngModel]="search()" (ngModelChange)="onSearch($event)" />
    </mat-form-field>

    @if (projects().length === 0 && !loading()) {
      <div class="empty-state">
        <mat-icon>folder_open</mat-icon>
        <p>{{ search() ? 'No projects match your search.' : 'No projects yet. Create the first one.' }}</p>
      </div>
    }

    <ul class="item-list">
      @for (project of projects(); track project.id) {
        <li class="item">
          <a class="item-main" [routerLink]="['/projects', project.id]">
            <mat-icon class="item-icon">folder</mat-icon>
            <div>
              <div class="item-title">{{ project.name }}</div>
              @if (project.description) {
                <div class="item-description">{{ project.description }}</div>
              }
              <div class="item-meta">{{ project.releaseCount }} release{{ project.releaseCount === 1 ? '' : 's' }}</div>
            </div>
          </a>
          <div class="item-actions">
            @if (project.access.canUpdate) {
              <button mat-icon-button matTooltip="Edit" aria-label="Edit" (click)="edit(project)"><mat-icon>edit</mat-icon></button>
            }
            @if (project.access.canDelete) {
              <button mat-icon-button matTooltip="Delete" aria-label="Delete" (click)="remove(project)"><mat-icon>delete</mat-icon></button>
            }
          </div>
        </li>
      }
    </ul>
  `
})
export class ProjectsPage implements OnInit {
  private readonly projectsApi = inject(ProjectsApi);
  private readonly dialog = inject(MatDialog);
  private readonly notify = inject(NotifyService);
  private searchTimer?: ReturnType<typeof setTimeout>;

  protected readonly projects = signal<ProjectSummary[]>([]);
  protected readonly search = signal('');
  protected readonly loading = signal(true);

  ngOnInit(): void {
    this.load();
  }

  protected onSearch(term: string): void {
    this.search.set(term);
    clearTimeout(this.searchTimer);
    this.searchTimer = setTimeout(() => this.load(), searchDelayMs);
  }

  protected async create(): Promise<void> {
    const values = await askNameAndDescription(this.dialog, { title: 'New project', nameLabel: 'Project name' });
    if (values && (await this.notify.attempt(() => this.projectsApi.create(values), 'Project created.'))) {
      await this.load();
    }
  }

  protected async edit(summary: ProjectSummary): Promise<void> {
    const values = await askNameAndDescription(this.dialog, {
      title: 'Edit project',
      nameLabel: 'Project name',
      initial: { name: summary.name, description: summary.description }
    });
    if (!values) {
      return;
    }

    const saved = await this.notify.attempt(async () => {
      const project = await this.projectsApi.getById(summary.id);
      await this.projectsApi.update(project, values);
    }, 'Project saved.');
    if (saved) {
      await this.load();
    }
  }

  protected async remove(project: ProjectSummary): Promise<void> {
    const confirmed = await confirm(this.dialog, {
      title: 'Delete project?',
      message: `"${project.name}" and all its releases, databases and scripts will be deleted.`,
      confirmLabel: 'Delete',
      destructive: true
    });
    if (confirmed && (await this.notify.attempt(() => this.projectsApi.delete(project.id), 'Project deleted.'))) {
      await this.load();
    }
  }

  private async load(): Promise<void> {
    this.loading.set(true);
    await this.notify.attempt(async () => this.projects.set(await this.projectsApi.getAll(this.search())));
    this.loading.set(false);
  }
}
