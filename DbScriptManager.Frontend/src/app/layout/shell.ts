import { Component, computed, inject } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { MatDividerModule } from '@angular/material/divider';
import { MatIconModule } from '@angular/material/icon';
import { MatMenuModule } from '@angular/material/menu';
import { MatToolbarModule } from '@angular/material/toolbar';
import { MatTooltipModule } from '@angular/material/tooltip';
import { Router, RouterLink, RouterOutlet } from '@angular/router';
import { AuthService } from '../core/auth/auth.service';
import { ThemeService } from '../core/theme.service';

/** Toolbar and page frame around every signed-in page. */
@Component({
  selector: 'app-shell',
  imports: [RouterOutlet, RouterLink, MatToolbarModule, MatButtonModule, MatIconModule, MatMenuModule, MatDividerModule, MatTooltipModule],
  template: `
    <mat-toolbar class="toolbar">
      <a class="brand" routerLink="/">
        <mat-icon>database</mat-icon>
        <span>DB Script Manager</span>
      </a>
      <span class="spacer"></span>
      <button mat-icon-button (click)="theme.toggle()" [matTooltip]="themeLabel()" [attr.aria-label]="themeLabel()">
        <mat-icon>{{ theme.theme() === 'dark' ? 'light_mode' : 'dark_mode' }}</mat-icon>
      </button>
      <button mat-button [matMenuTriggerFor]="userMenu" class="user-button">
        <mat-icon>account_circle</mat-icon>
        {{ auth.user()?.displayName }}
      </button>
      <mat-menu #userMenu="matMenu">
        <div class="menu-caption">{{ auth.user()?.userName }} · {{ auth.user()?.role }}</div>
        <mat-divider />
        <a mat-menu-item routerLink="/change-password"><mat-icon>password</mat-icon>Change password</a>
        <a mat-menu-item routerLink="/account/api-keys"><mat-icon>key</mat-icon>API keys (AI assistants)</a>
        @if (auth.isAdmin()) {
          <a mat-menu-item routerLink="/admin/users"><mat-icon>group</mat-icon>Users</a>
          <a mat-menu-item routerLink="/admin/audit"><mat-icon>manage_search</mat-icon>Audit log</a>
          <a mat-menu-item routerLink="/admin/import"><mat-icon>upload_file</mat-icon>Import old backup</a>
        }
        <mat-divider />
        <button mat-menu-item (click)="signOut()"><mat-icon>logout</mat-icon>Sign out</button>
      </mat-menu>
    </mat-toolbar>
    <main class="page">
      <router-outlet />
    </main>
  `,
  styles: `
    .toolbar { position: sticky; top: 0; z-index: 10; border-bottom: 1px solid var(--mat-sys-outline-variant); }
    .brand { display: flex; align-items: center; gap: 8px; color: inherit; text-decoration: none; font-weight: 600; }
    .spacer { flex: 1; }
    .user-button mat-icon { margin-right: 4px; }
    .menu-caption { padding: 8px 16px; font-size: 12px; color: var(--mat-sys-on-surface-variant); }
    .page { max-width: 1100px; margin: 0 auto; padding: 24px 16px 48px; }
  `
})
export class Shell {
  protected readonly auth = inject(AuthService);
  protected readonly theme = inject(ThemeService);
  protected readonly themeLabel = computed(() => (this.theme.theme() === 'dark' ? 'Light theme' : 'Dark theme'));
  private readonly router = inject(Router);

  protected async signOut(): Promise<void> {
    await this.auth.logout();
    await this.router.navigate(['/login']);
  }
}
