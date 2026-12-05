import { Component, computed, input, model } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { MatCheckboxModule } from '@angular/material/checkbox';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatIconModule } from '@angular/material/icon';
import { MatSelectModule } from '@angular/material/select';
import { MatTooltipModule } from '@angular/material/tooltip';
import { ProjectPermission, ProjectSummary } from '../../core/api/api-types';

type Right = 'canCreate' | 'canRead' | 'canUpdate' | 'canDelete';

const rights: { key: Right; label: string; hint: string }[] = [
  { key: 'canCreate', label: 'Create', hint: 'Add releases, databases and scripts' },
  { key: 'canRead', label: 'Read', hint: 'See the project and download bundles' },
  { key: 'canUpdate', label: 'Update', hint: 'Edit, reorder and restore; complete releases (release managers)' },
  { key: 'canDelete', label: 'Delete', hint: 'Delete releases, databases and scripts' }
];

/**
 * The "Project access" part of the user dialogs: which projects the user may see, and per project
 * whether they may create, update and delete. Any of those includes Read.
 */
@Component({
  selector: 'app-project-access-editor',
  imports: [MatCheckboxModule, MatSelectModule, MatFormFieldModule, MatButtonModule, MatIconModule, MatTooltipModule],
  template: `
    <section class="access">
      <h3>Project access</h3>
      @if (isAdmin()) {
        <p class="note">Admins can work in every project. The list below applies if the role changes.</p>
      }

      @if (permissions().length) {
        <div class="grid" role="table" aria-label="Project access">
          <div class="row head" role="row">
            <span class="project" role="columnheader">Project</span>
            @for (right of rights; track right.key) {
              <span role="columnheader" [matTooltip]="right.hint">{{ right.label }}</span>
            }
            <span role="columnheader"></span>
          </div>
          @for (permission of permissions(); track permission.projectId) {
            <div class="row" role="row">
              <span class="project" role="cell">{{ permission.projectName }}</span>
              @for (right of rights; track right.key) {
                <span role="cell">
                  <mat-checkbox
                    [checked]="permission[right.key]"
                    (change)="setRight(permission, right.key, $event.checked)"
                    [aria-label]="right.label + ' in ' + permission.projectName" />
                </span>
              }
              <span role="cell">
                <button mat-icon-button type="button" matTooltip="Remove access" [attr.aria-label]="'Remove access to ' + permission.projectName"
                  (click)="remove(permission)">
                  <mat-icon>close</mat-icon>
                </button>
              </span>
            </div>
          }
        </div>
      } @else {
        <p class="note">No projects yet. The user can still create projects of their own.</p>
      }

      @if (addableProjects().length) {
        <mat-form-field class="add" subscriptSizing="dynamic">
          <mat-label>Add project</mat-label>
          <mat-select (selectionChange)="add($event.value); $event.source.value = null">
            @for (project of addableProjects(); track project.id) {
              <mat-option [value]="project">{{ project.name }}</mat-option>
            }
          </mat-select>
        </mat-form-field>
      }
    </section>
  `,
  styles: `
    h3 { font: var(--mat-sys-title-small); margin: 8px 0 4px; }
    .note { margin: 0 0 8px; color: var(--mat-sys-on-surface-variant); font: var(--mat-sys-body-small); }
    .grid { border: 1px solid var(--mat-sys-outline-variant); border-radius: 12px; overflow: hidden; margin-bottom: 12px; }
    .row { display: grid; grid-template-columns: minmax(0, 1fr) repeat(4, 64px) 48px; align-items: center; padding: 0 8px; }
    .row + .row { border-top: 1px solid var(--mat-sys-outline-variant); }
    .row > span:not(.project) { text-align: center; }
    .head { font: var(--mat-sys-label-medium); color: var(--mat-sys-on-surface-variant); min-height: 40px; }
    .project { overflow: hidden; text-overflow: ellipsis; white-space: nowrap; }
    .add { width: 100%; }
    @media (max-width: 520px) { .row { grid-template-columns: minmax(0, 1fr) repeat(4, 44px) 40px; } }
  `
})
export class ProjectAccessEditor {
  /** Every project, to pick from. */
  readonly projects = input.required<ProjectSummary[]>();
  readonly isAdmin = input(false);
  readonly permissions = model.required<ProjectPermission[]>();

  protected readonly rights = rights;
  protected readonly addableProjects = computed(() => {
    const granted = new Set(this.permissions().map(p => p.projectId));
    return this.projects().filter(p => !granted.has(p.id));
  });

  protected add(project: ProjectSummary): void {
    const added: ProjectPermission = {
      projectId: project.id, projectName: project.name, canCreate: false, canRead: true, canUpdate: false, canDelete: false
    };
    this.permissions.update(list => [...list, added].sort((a, b) => a.projectName.localeCompare(b.projectName)));
  }

  protected remove(permission: ProjectPermission): void {
    this.permissions.update(list => list.filter(p => p !== permission));
  }

  /** Any right to change includes Read; taking Read away takes the other rights too. */
  protected setRight(permission: ProjectPermission, right: Right, checked: boolean): void {
    const changed = right === 'canRead' && !checked
      ? { ...permission, canCreate: false, canRead: false, canUpdate: false, canDelete: false }
      : { ...permission, [right]: checked, canRead: permission.canRead || checked };
    this.permissions.update(list => list.map(p => (p === permission ? changed : p)));
  }
}
