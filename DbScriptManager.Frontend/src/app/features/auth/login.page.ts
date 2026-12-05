import { Component, inject, input, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatIconModule } from '@angular/material/icon';
import { MatInputModule } from '@angular/material/input';
import { Router } from '@angular/router';
import { ApiError } from '../../core/api/api-client';
import { AuthService } from '../../core/auth/auth.service';

@Component({
  selector: 'app-login-page',
  imports: [ReactiveFormsModule, MatCardModule, MatFormFieldModule, MatInputModule, MatButtonModule, MatIconModule],
  template: `
    <div class="centered">
      <mat-card class="auth-card">
        <mat-card-header>
          <mat-icon mat-card-avatar>database</mat-icon>
          <mat-card-title>DB Script Manager</mat-card-title>
          <mat-card-subtitle>Sign in to continue</mat-card-subtitle>
        </mat-card-header>
        <form [formGroup]="form" (ngSubmit)="signIn()">
          <mat-card-content class="stack">
            <mat-form-field>
              <mat-label>User name</mat-label>
              <input matInput formControlName="userName" autocomplete="username" />
            </mat-form-field>
            <mat-form-field>
              <mat-label>Password</mat-label>
              <input matInput type="password" formControlName="password" autocomplete="current-password" />
            </mat-form-field>
            @if (error()) {
              <p class="form-error" role="alert">{{ error() }}</p>
            }
          </mat-card-content>
          <mat-card-actions align="end">
            <button mat-flat-button type="submit" [disabled]="busy()">Sign in</button>
          </mat-card-actions>
        </form>
      </mat-card>
    </div>
  `
})
export class LoginPage {
  /** Where to go after signing in (set by the guard). */
  readonly returnUrl = input<string>('/');

  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);

  protected readonly busy = signal(false);
  protected readonly error = signal('');
  protected readonly form = inject(FormBuilder).nonNullable.group({
    userName: ['', Validators.required],
    password: ['', Validators.required]
  });

  protected async signIn(): Promise<void> {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }

    this.busy.set(true);
    this.error.set('');
    try {
      const { userName, password } = this.form.getRawValue();
      const user = await this.auth.login(userName, password);
      await this.router.navigateByUrl(user.mustChangePassword ? '/change-password' : this.returnUrl() || '/');
    } catch (error) {
      this.error.set(error instanceof ApiError ? error.message : 'Sign-in failed.');
    } finally {
      this.busy.set(false);
    }
  }
}
