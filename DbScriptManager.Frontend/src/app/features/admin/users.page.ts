import { DatePipe } from '@angular/common';
import { Component, OnInit, inject, signal } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { MatDialog } from '@angular/material/dialog';
import { MatIconModule } from '@angular/material/icon';
import { MatTableModule } from '@angular/material/table';
import { MatTooltipModule } from '@angular/material/tooltip';
import { ProjectSummary, UserDetails } from '../../core/api/api-types';
import { NotifyService } from '../../core/notify.service';
import { AdminApi } from '../../services/admin.api';
import { ProjectsApi } from '../../services/projects.api';
import { Breadcrumbs } from '../../shared/breadcrumbs';
import { askNewUser, askTemporaryPassword, askUserEdit } from './user.dialogs';

@Component({
  selector: 'app-users-page',
  imports: [MatTableModule, MatButtonModule, MatIconModule, MatTooltipModule, DatePipe, Breadcrumbs],
  template: `
    <app-breadcrumbs [items]="[{ label: 'Projects', link: ['/'] }, { label: 'Users' }]" />
    <header class="page-header">
      <div>
        <h1>Users</h1>
        <p class="subtitle">Who can sign in, and what they may do.</p>
      </div>
      <button mat-flat-button (click)="create()"><mat-icon>person_add</mat-icon>New user</button>
    </header>

    <table mat-table [dataSource]="users()" class="users-table">
      <ng-container matColumnDef="userName">
        <th mat-header-cell *matHeaderCellDef>User name</th>
        <td mat-cell *matCellDef="let user">{{ user.userName }}</td>
      </ng-container>
      <ng-container matColumnDef="displayName">
        <th mat-header-cell *matHeaderCellDef>Name</th>
        <td mat-cell *matCellDef="let user">{{ user.displayName }}</td>
      </ng-container>
      <ng-container matColumnDef="role">
        <th mat-header-cell *matHeaderCellDef>Role</th>
        <td mat-cell *matCellDef="let user">{{ user.role }}</td>
      </ng-container>
      <ng-container matColumnDef="projects">
        <th mat-header-cell *matHeaderCellDef>Projects</th>
        <td mat-cell *matCellDef="let user" class="projects-cell">{{ projectsOf(user) }}</td>
      </ng-container>
      <ng-container matColumnDef="status">
        <th mat-header-cell *matHeaderCellDef>Status</th>
        <td mat-cell *matCellDef="let user">
          @if (!user.isActive) {
            Inactive
          } @else if (user.lockoutEndsAt && isLocked(user)) {
            <span [matTooltip]="'Until ' + (user.lockoutEndsAt | date: 'shortTime')">Locked</span>
          } @else if (user.mustChangePassword) {
            Temporary password
          } @else {
            Active
          }
        </td>
      </ng-container>
      <ng-container matColumnDef="actions">
        <th mat-header-cell *matHeaderCellDef></th>
        <td mat-cell *matCellDef="let user" class="actions-cell">
          <button mat-icon-button matTooltip="Edit" aria-label="Edit" (click)="edit(user)"><mat-icon>edit</mat-icon></button>
          <button mat-icon-button matTooltip="Reset password" aria-label="Reset password" (click)="resetPassword(user)"><mat-icon>lock_reset</mat-icon></button>
        </td>
      </ng-container>
      <tr mat-header-row *matHeaderRowDef="columns"></tr>
      <tr mat-row *matRowDef="let row; columns: columns"></tr>
    </table>
  `,
  styles: `
    .users-table { width: 100%; border-radius: 12px; overflow: hidden; }
    .actions-cell { text-align: right; white-space: nowrap; }
    .projects-cell { color: var(--mat-sys-on-surface-variant); max-width: 320px; }
  `
})
export class UsersPage implements OnInit {
  private readonly adminApi = inject(AdminApi);
  private readonly projectsApi = inject(ProjectsApi);
  private readonly dialog = inject(MatDialog);
  private readonly notify = inject(NotifyService);

  protected readonly columns = ['userName', 'displayName', 'role', 'projects', 'status', 'actions'];
  protected readonly users = signal<UserDetails[]>([]);
  /** Every project (an Admin sees them all), to grant access to. */
  private readonly projects = signal<ProjectSummary[]>([]);

  ngOnInit(): void {
    this.load();
  }

  protected projectsOf(user: UserDetails): string {
    if (user.role === 'Admin') {
      return 'All (Admin)';
    }
    return user.projectPermissions.map(p => p.projectName).join(', ') || 'None';
  }

  protected isLocked(user: UserDetails): boolean {
    return !!user.lockoutEndsAt && new Date(user.lockoutEndsAt) > new Date();
  }

  protected async create(): Promise<void> {
    const request = await askNewUser(this.dialog, this.projects());
    if (request && (await this.notify.attempt(() => this.adminApi.createUser(request), 'User created.'))) {
      await this.load();
    }
  }

  protected async edit(user: UserDetails): Promise<void> {
    const changes = await askUserEdit(this.dialog, { user, projects: this.projects() });
    const saved = changes && (await this.notify.attempt(
      () => this.adminApi.updateUser({ id: user.id, version: user.audit.version, ...changes }),
      'User saved.'
    ));
    if (saved) {
      await this.load();
    }
  }

  protected async resetPassword(user: UserDetails): Promise<void> {
    const temporaryPassword = await askTemporaryPassword(this.dialog, user);
    if (temporaryPassword) {
      await this.notify.attempt(() => this.adminApi.resetPassword(user.id, temporaryPassword), 'Password reset.');
      await this.load();
    }
  }

  private async load(): Promise<void> {
    await this.notify.attempt(async () => {
      const [users, projects] = await Promise.all([this.adminApi.getUsers(), this.projectsApi.getAll()]);
      this.users.set(users);
      this.projects.set(projects);
    });
  }
}
