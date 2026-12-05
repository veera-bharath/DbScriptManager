import { Component, computed, inject, signal } from '@angular/core';
import { AbstractControl, FormBuilder, ReactiveFormsModule, ValidationErrors, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { Router } from '@angular/router';
import { ApiError } from '../../core/api/api-client';
import { AuthService } from '../../core/auth/auth.service';
import { NotifyService } from '../../core/notify.service';

const minimumLength = 10;

function passwordsMatch(group: AbstractControl): ValidationErrors | null {
  const { newPassword, confirmPassword } = group.value as { newPassword: string; confirmPassword: string };
  return newPassword === confirmPassword ? null : { mismatch: true };
}

/** Voluntary change, or the forced change after signing in with a temporary password. */
@Component({
  selector: 'app-change-password-page',
  imports: [ReactiveFormsModule, MatCardModule, MatFormFieldModule, MatInputModule, MatButtonModule],
  template: `
    <div class="centered">
      <mat-card class="auth-card">
        <mat-card-header>
          <mat-card-title>Change password</mat-card-title>
          @if (isForced()) {
            <mat-card-subtitle>You signed in with a temporary password. Choose your own to continue.</mat-card-subtitle>
          }
        </mat-card-header>
        <form [formGroup]="form" (ngSubmit)="save()">
          <mat-card-content class="stack">
            <mat-form-field>
              <mat-label>Current password</mat-label>
              <input matInput type="password" formControlName="currentPassword" autocomplete="current-password" />
            </mat-form-field>
            <mat-form-field>
              <mat-label>New password</mat-label>
              <input matInput type="password" formControlName="newPassword" autocomplete="new-password" />
              <mat-hint>At least {{ minimumLength }} characters.</mat-hint>
            </mat-form-field>
            <mat-form-field>
              <mat-label>Repeat new password</mat-label>
              <input matInput type="password" formControlName="confirmPassword" autocomplete="new-password" />
            </mat-form-field>
            @if (form.hasError('mismatch') && form.controls.confirmPassword.touched) {
              <p class="form-error">The new passwords don't match.</p>
            }
            @if (error()) {
              <p class="form-error" role="alert">{{ error() }}</p>
            }
          </mat-card-content>
          <mat-card-actions align="end">
            @if (!isForced()) {
              <button mat-button type="button" (click)="router.navigateByUrl('/')">Cancel</button>
            }
            <button mat-flat-button type="submit" [disabled]="busy()">Change password</button>
          </mat-card-actions>
        </form>
      </mat-card>
    </div>
  `
})
export class ChangePasswordPage {
  private readonly auth = inject(AuthService);
  private readonly notify = inject(NotifyService);
  protected readonly router = inject(Router);

  protected readonly minimumLength = minimumLength;
  protected readonly isForced = computed(() => this.auth.mustChangePassword());
  protected readonly busy = signal(false);
  protected readonly error = signal('');
  protected readonly form = inject(FormBuilder).nonNullable.group(
    {
      currentPassword: ['', Validators.required],
      newPassword: ['', [Validators.required, Validators.minLength(minimumLength)]],
      confirmPassword: ['', Validators.required]
    },
    { validators: passwordsMatch }
  );

  protected async save(): Promise<void> {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }

    this.busy.set(true);
    this.error.set('');
    try {
      const { currentPassword, newPassword } = this.form.getRawValue();
      await this.auth.changePassword(currentPassword, newPassword);
      this.notify.success('Password changed.');
      await this.router.navigateByUrl('/');
    } catch (error) {
      this.error.set(error instanceof ApiError ? firstFieldError(error) : 'Changing the password failed.');
    } finally {
      this.busy.set(false);
    }
  }
}

function firstFieldError(error: ApiError): string {
  return Object.values(error.fieldErrors).flat()[0] ?? error.message;
}
