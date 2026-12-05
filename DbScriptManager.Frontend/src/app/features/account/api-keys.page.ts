import { DatePipe } from '@angular/common';
import { Component, OnInit, inject, signal } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { MatDialog } from '@angular/material/dialog';
import { MatIconModule } from '@angular/material/icon';
import { MatTableModule } from '@angular/material/table';
import { MatTooltipModule } from '@angular/material/tooltip';
import { ApiKeySummary } from '../../core/api/api-types';
import { NotifyService } from '../../core/notify.service';
import { ApiKeysApi } from '../../services/api-keys.api';
import { Breadcrumbs } from '../../shared/breadcrumbs';
import { confirm } from '../../shared/confirm-dialog';
import { askNewApiKey, showCreatedApiKey } from './api-key.dialogs';

/** Personal API keys that let MCP clients (e.g. Claude Code) work with scripts on your behalf. */
@Component({
  selector: 'app-api-keys-page',
  imports: [MatTableModule, MatButtonModule, MatIconModule, MatTooltipModule, DatePipe, Breadcrumbs],
  template: `
    <app-breadcrumbs [items]="[{ label: 'Projects', link: ['/'] }, { label: 'API keys' }]" />
    <header class="page-header">
      <div>
        <h1>API keys</h1>
        <p class="subtitle">
          Let an AI assistant such as Claude Code read and edit scripts as you, through the MCP server.
          Everything it changes is recorded under your name with source "Mcp".
        </p>
      </div>
      <button mat-flat-button (click)="create()"><mat-icon>key</mat-icon>New key</button>
    </header>

    @if (keys().length === 0) {
      <div class="empty-state">
        <mat-icon>key_off</mat-icon>
        <p>You have no API keys.</p>
      </div>
    } @else {
      <table mat-table [dataSource]="keys()" class="keys-table">
        <ng-container matColumnDef="name">
          <th mat-header-cell *matHeaderCellDef>Name</th>
          <td mat-cell *matCellDef="let key">{{ key.name }}</td>
        </ng-container>
        <ng-container matColumnDef="prefix">
          <th mat-header-cell *matHeaderCellDef>Key</th>
          <td mat-cell *matCellDef="let key"><code>{{ key.prefix }}…</code></td>
        </ng-container>
        <ng-container matColumnDef="lastUsed">
          <th mat-header-cell *matHeaderCellDef>Last used</th>
          <td mat-cell *matCellDef="let key">{{ key.lastUsedAt ? (key.lastUsedAt | date: 'medium') : 'Never' }}</td>
        </ng-container>
        <ng-container matColumnDef="status">
          <th mat-header-cell *matHeaderCellDef>Status</th>
          <td mat-cell *matCellDef="let key">{{ statusOf(key) }}</td>
        </ng-container>
        <ng-container matColumnDef="actions">
          <th mat-header-cell *matHeaderCellDef></th>
          <td mat-cell *matCellDef="let key" class="actions-cell">
            @if (isActive(key)) {
              <button mat-icon-button matTooltip="Revoke" aria-label="Revoke" (click)="revoke(key)"><mat-icon>block</mat-icon></button>
            }
          </td>
        </ng-container>
        <tr mat-header-row *matHeaderRowDef="columns"></tr>
        <tr mat-row *matRowDef="let row; columns: columns" [class.inactive]="!isActive(row)"></tr>
      </table>
    }
  `,
  styles: `
    .keys-table { width: 100%; border-radius: 12px; overflow: hidden; }
    .actions-cell { text-align: right; }
    .inactive { opacity: 0.55; }
  `
})
export class ApiKeysPage implements OnInit {
  private readonly apiKeysApi = inject(ApiKeysApi);
  private readonly dialog = inject(MatDialog);
  private readonly notify = inject(NotifyService);

  protected readonly columns = ['name', 'prefix', 'lastUsed', 'status', 'actions'];
  protected readonly keys = signal<ApiKeySummary[]>([]);

  ngOnInit(): void {
    this.load();
  }

  protected isActive(key: ApiKeySummary): boolean {
    return !key.revokedAt && !this.isExpired(key);
  }

  protected statusOf(key: ApiKeySummary): string {
    if (key.revokedAt) {
      return 'Revoked';
    }
    if (this.isExpired(key)) {
      return 'Expired';
    }
    return key.expiresAt ? `Active until ${new Date(key.expiresAt).toLocaleDateString()}` : 'Active, never expires';
  }

  private isExpired(key: ApiKeySummary): boolean {
    return !!key.expiresAt && new Date(key.expiresAt) <= new Date();
  }

  protected async create(): Promise<void> {
    const request = await askNewApiKey(this.dialog);
    if (!request) {
      return;
    }

    try {
      const created = await this.apiKeysApi.create(request.name, request.expiresInDays);
      await this.load();
      await showCreatedApiKey(this.dialog, created.key);
    } catch (error) {
      this.notify.error(error);
    }
  }

  protected async revoke(key: ApiKeySummary): Promise<void> {
    const confirmed = await confirm(this.dialog, {
      title: 'Revoke key?',
      message: `"${key.name}" stops working immediately. Tools using it will need a new key.`,
      confirmLabel: 'Revoke',
      destructive: true
    });
    if (confirmed && (await this.notify.attempt(() => this.apiKeysApi.revoke(key.id), 'Key revoked.'))) {
      await this.load();
    }
  }

  private async load(): Promise<void> {
    await this.notify.attempt(async () => this.keys.set(await this.apiKeysApi.getMine()));
  }
}
