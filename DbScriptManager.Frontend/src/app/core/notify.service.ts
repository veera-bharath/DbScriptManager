import { Injectable, inject } from '@angular/core';
import { MatSnackBar } from '@angular/material/snack-bar';
import { ApiError } from './api/api-client';

@Injectable({ providedIn: 'root' })
export class NotifyService {
  private readonly snackBar = inject(MatSnackBar);

  success(message: string): void {
    this.snackBar.open(message, undefined, { duration: 2500 });
  }

  error(error: unknown): void {
    const message = error instanceof ApiError ? error.message : 'Something went wrong. Please try again.';
    this.snackBar.open(message, 'Dismiss', { duration: 6000, panelClass: 'snack-error' });
  }

  /** Runs an action, showing its success message or the error. Returns false when it failed. */
  async attempt(action: () => Promise<unknown>, successMessage?: string): Promise<boolean> {
    try {
      await action();
      if (successMessage) {
        this.success(successMessage);
      }
      return true;
    } catch (error) {
      this.error(error);
      return false;
    }
  }
}
