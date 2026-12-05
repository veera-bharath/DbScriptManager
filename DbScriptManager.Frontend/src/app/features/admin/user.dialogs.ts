import { Component, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatCheckboxModule } from '@angular/material/checkbox';
import { MAT_DIALOG_DATA, MatDialog, MatDialogModule, MatDialogRef } from '@angular/material/dialog';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { firstValueFrom } from 'rxjs';
import {
  CreateUserRequest, ProjectPermission, ProjectPermissionRequest, ProjectSummary, UserDetails, UserRole
} from '../../core/api/api-types';
import { ProjectAccessEditor } from './project-access-editor';

const minimumPasswordLength = 10;
const dialogWidth = '640px';

export const roles: { value: UserRole; label: string }[] = [
  { value: 'User', label: 'User — works in the projects below' },
  { value: 'ReleaseManager', label: 'Release manager — also completes releases' },
  { value: 'Admin', label: 'Admin — every project, and manages users' }
];

const dialogImports = [
  MatDialogModule, MatButtonModule, MatFormFieldModule, MatInputModule, MatSelectModule, MatCheckboxModule, ReactiveFormsModule
];
const userDialogImports = [...dialogImports, ProjectAccessEditor];

/** Sends only what the API reads; the project name is just for display. */
function toRequests(permissions: ProjectPermission[]): ProjectPermissionRequest[] {
  return permissions.map(({ projectId, canCreate, canRead, canUpdate, canDelete }) =>
    ({ projectId, canCreate, canRead, canUpdate, canDelete }));
}

/** New user with a temporary password they must change at first sign-in. */
@Component({
  selector: 'app-create-user-dialog',
  imports: userDialogImports,
  template: `
    <h2 mat-dialog-title>New user</h2>
    <form [formGroup]="form" (ngSubmit)="save()">
      <mat-dialog-content class="stack">
        <mat-form-field>
          <mat-label>User name</mat-label>
          <input matInput formControlName="userName" maxlength="100" autocomplete="off" />
          <mat-hint>Letters, digits and . _ - &#64;</mat-hint>
        </mat-form-field>
        <mat-form-field>
          <mat-label>Display name</mat-label>
          <input matInput formControlName="displayName" maxlength="200" />
        </mat-form-field>
        <mat-form-field>
          <mat-label>Role</mat-label>
          <mat-select formControlName="role">
            @for (role of roles; track role.value) {
              <mat-option [value]="role.value">{{ role.label }}</mat-option>
            }
          </mat-select>
        </mat-form-field>
        <mat-form-field>
          <mat-label>Temporary password</mat-label>
          <input matInput formControlName="temporaryPassword" autocomplete="new-password" />
          <mat-hint>At least {{ minimumPasswordLength }} characters. Share it with the user; they must change it.</mat-hint>
        </mat-form-field>
        <app-project-access-editor [projects]="projects" [isAdmin]="form.controls.role.value === 'Admin'" [(permissions)]="permissions" />
      </mat-dialog-content>
      <mat-dialog-actions align="end">
        <button mat-button type="button" mat-dialog-close>Cancel</button>
        <button mat-flat-button type="submit">Create</button>
      </mat-dialog-actions>
    </form>
  `
})
export class CreateUserDialog {
  protected readonly projects = inject<ProjectSummary[]>(MAT_DIALOG_DATA);
  private readonly dialogRef = inject(MatDialogRef<CreateUserDialog, CreateUserRequest>);
  protected readonly roles = roles;
  protected readonly minimumPasswordLength = minimumPasswordLength;
  protected readonly permissions = signal<ProjectPermission[]>([]);
  protected readonly form = inject(FormBuilder).nonNullable.group({
    userName: ['', [Validators.required, Validators.pattern(/^[A-Za-z0-9._\-@]+$/)]],
    displayName: ['', Validators.required],
    role: ['User' as UserRole, Validators.required],
    temporaryPassword: ['', [Validators.required, Validators.minLength(minimumPasswordLength)]]
  });

  protected save(): void {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }
    this.dialogRef.close({ ...this.form.getRawValue(), projectPermissions: toRequests(this.permissions()) });
  }
}

export interface UserEdit {
  displayName: string;
  role: UserRole;
  isActive: boolean;
  projectPermissions: ProjectPermissionRequest[];
}

export interface UserEditOptions {
  user: UserDetails;
  projects: ProjectSummary[];
}

@Component({
  selector: 'app-edit-user-dialog',
  imports: userDialogImports,
  template: `
    <h2 mat-dialog-title>Edit {{ data.user.userName }}</h2>
    <form [formGroup]="form" (ngSubmit)="save()">
      <mat-dialog-content class="stack">
        <mat-form-field>
          <mat-label>Display name</mat-label>
          <input matInput formControlName="displayName" maxlength="200" />
        </mat-form-field>
        <mat-form-field>
          <mat-label>Role</mat-label>
          <mat-select formControlName="role">
            @for (role of roles; track role.value) {
              <mat-option [value]="role.value">{{ role.label }}</mat-option>
            }
          </mat-select>
        </mat-form-field>
        <mat-checkbox formControlName="isActive">Active (inactive users can't sign in)</mat-checkbox>
        <app-project-access-editor [projects]="data.projects" [isAdmin]="form.controls.role.value === 'Admin'" [(permissions)]="permissions" />
      </mat-dialog-content>
      <mat-dialog-actions align="end">
        <button mat-button type="button" mat-dialog-close>Cancel</button>
        <button mat-flat-button type="submit">Save</button>
      </mat-dialog-actions>
    </form>
  `
})
export class EditUserDialog {
  protected readonly data = inject<UserEditOptions>(MAT_DIALOG_DATA);
  private readonly dialogRef = inject(MatDialogRef<EditUserDialog, UserEdit>);
  protected readonly roles = roles;
  protected readonly permissions = signal<ProjectPermission[]>(this.data.user.projectPermissions);
  protected readonly form = inject(FormBuilder).nonNullable.group({
    displayName: [this.data.user.displayName, Validators.required],
    role: [this.data.user.role, Validators.required],
    isActive: [this.data.user.isActive]
  });

  protected save(): void {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }
    this.dialogRef.close({ ...this.form.getRawValue(), projectPermissions: toRequests(this.permissions()) });
  }
}

@Component({
  selector: 'app-reset-password-dialog',
  imports: dialogImports,
  template: `
    <h2 mat-dialog-title>Reset password for {{ user.userName }}</h2>
    <form [formGroup]="form" (ngSubmit)="save()">
      <mat-dialog-content class="stack">
        <p>The user is signed out everywhere and must choose a new password at next sign-in.</p>
        <mat-form-field>
          <mat-label>Temporary password</mat-label>
          <input matInput formControlName="temporaryPassword" autocomplete="new-password" />
          <mat-hint>At least {{ minimumPasswordLength }} characters.</mat-hint>
        </mat-form-field>
      </mat-dialog-content>
      <mat-dialog-actions align="end">
        <button mat-button type="button" mat-dialog-close>Cancel</button>
        <button mat-flat-button type="submit">Reset password</button>
      </mat-dialog-actions>
    </form>
  `
})
export class ResetPasswordDialog {
  protected readonly user = inject<UserDetails>(MAT_DIALOG_DATA);
  private readonly dialogRef = inject(MatDialogRef<ResetPasswordDialog, string>);
  protected readonly minimumPasswordLength = minimumPasswordLength;
  protected readonly form = inject(FormBuilder).nonNullable.group({
    temporaryPassword: ['', [Validators.required, Validators.minLength(minimumPasswordLength)]]
  });

  protected save(): void {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }
    this.dialogRef.close(this.form.getRawValue().temporaryPassword);
  }
}

export function askNewUser(dialog: MatDialog, projects: ProjectSummary[]): Promise<CreateUserRequest | undefined> {
  return firstValueFrom(dialog.open(CreateUserDialog, { data: projects, width: dialogWidth }).afterClosed());
}

export function askUserEdit(dialog: MatDialog, options: UserEditOptions): Promise<UserEdit | undefined> {
  return firstValueFrom(dialog.open(EditUserDialog, { data: options, width: dialogWidth }).afterClosed());
}

export function askTemporaryPassword(dialog: MatDialog, user: UserDetails): Promise<string | undefined> {
  return firstValueFrom(dialog.open(ResetPasswordDialog, { data: user, width: '520px' }).afterClosed());
}
