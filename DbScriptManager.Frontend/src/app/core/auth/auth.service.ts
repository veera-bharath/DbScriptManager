import { HttpBackend, HttpClient } from '@angular/common/http';
import { Injectable, computed, inject, signal } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { ApiClient } from '../api/api-client';
import { AuthResponse, ResponseModel, UserProfile } from '../api/api-types';

/**
 * Holds the signed-in user and the short-lived access token (in memory only).
 * The long-lived refresh token is an HttpOnly cookie the browser sends to /v1/Auth by itself.
 */
@Injectable({ providedIn: 'root' })
export class AuthService {
  private readonly api = inject(ApiClient);
  // Refresh bypasses interceptors, so a failing refresh can't trigger another refresh.
  private readonly rawHttp = new HttpClient(inject(HttpBackend));
  private refreshInFlight: Promise<boolean> | null = null;

  private readonly accessToken = signal<string | null>(null);
  readonly user = signal<UserProfile | null>(null);

  readonly isSignedIn = computed(() => this.user() !== null);
  readonly mustChangePassword = computed(() => this.user()?.mustChangePassword ?? false);
  readonly isAdmin = computed(() => this.user()?.role === 'Admin');
  readonly canManageReleases = computed(() => ['ReleaseManager', 'Admin'].includes(this.user()?.role ?? ''));

  token(): string | null {
    return this.accessToken();
  }

  async login(userName: string, password: string): Promise<UserProfile> {
    return this.startSession(await this.api.call<AuthResponse>('Auth/Login', { userName, password }));
  }

  async changePassword(currentPassword: string, newPassword: string): Promise<void> {
    this.startSession(await this.api.call<AuthResponse>('Auth/ChangePassword', { currentPassword, newPassword }));
  }

  async logout(): Promise<void> {
    try {
      await this.api.call('Auth/Logout');
    } finally {
      this.clear();
    }
  }

  /**
   * Gets a new access token using the refresh cookie. Concurrent callers share one request,
   * because the server rotates the cookie and would treat a second use as theft.
   */
  refresh(): Promise<boolean> {
    this.refreshInFlight ??= this.refreshOnce().finally(() => (this.refreshInFlight = null));
    return this.refreshInFlight;
  }

  clear(): void {
    this.accessToken.set(null);
    this.user.set(null);
  }

  private async refreshOnce(): Promise<boolean> {
    try {
      const response = await firstValueFrom(
        this.rawHttp.post<ResponseModel<AuthResponse>>('/v1/Auth/Refresh', {}, { headers: { 'X-Client': 'web' } })
      );
      this.startSession(response.output!);
      return true;
    } catch {
      this.clear();
      return false;
    }
  }

  private startSession(session: AuthResponse): UserProfile {
    this.accessToken.set(session.accessToken);
    this.user.set(session.user);
    return session.user;
  }
}
