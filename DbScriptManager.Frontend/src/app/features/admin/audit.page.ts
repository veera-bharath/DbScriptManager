import { DatePipe } from '@angular/common';
import { Component, OnInit, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatIconModule } from '@angular/material/icon';
import { MatInputModule } from '@angular/material/input';
import { MatPaginatorModule, PageEvent } from '@angular/material/paginator';
import { MatSelectModule } from '@angular/material/select';
import { MatTableModule } from '@angular/material/table';
import { AuditAction, AuditLogEntry, AuditLogRequest, ChangeSource } from '../../core/api/api-types';
import { NotifyService } from '../../core/notify.service';
import { AdminApi } from '../../services/admin.api';
import { Breadcrumbs } from '../../shared/breadcrumbs';
import { changeSourceLabel, changeSources } from '../../shared/change-source';

const searchDelayMs = 300;

const entityTypes: { value: string; label: string }[] = [
  { value: 'Project', label: 'Project' },
  { value: 'Release', label: 'Release' },
  { value: 'TargetDatabase', label: 'Database' },
  { value: 'Script', label: 'Script' },
  { value: 'User', label: 'User' },
  { value: 'ProjectPermission', label: 'Project access' }
];

/** Field names as people know them; anything else is shown as stored. */
const fieldLabels: Record<string, string> = {
  Content: 'SQL',
  SortOrder: 'order',
  IsDeleted: 'deleted',
  PasswordHash: 'password',
  SecurityStamp: 'sessions',
  MustChangePassword: 'temporary password',
  IsActive: 'active',
  CompletedAt: 'completed',
  CompletedBy: 'completed by',
  CanCreate: 'create',
  CanRead: 'read',
  CanUpdate: 'update',
  CanDelete: 'delete'
};

const actions: AuditAction[] = ['Created', 'Updated', 'Deleted'];

/** Who changed what and from where (web app, API or AI assistant). Admin only. */
@Component({
  selector: 'app-audit-page',
  imports: [
    FormsModule,
    MatFormFieldModule,
    MatInputModule,
    MatSelectModule,
    MatIconModule,
    MatTableModule,
    MatPaginatorModule,
    DatePipe,
    Breadcrumbs
  ],
  template: `
    <app-breadcrumbs [items]="[{ label: 'Projects', link: ['/'] }, { label: 'Audit log' }]" />
    <header class="page-header">
      <div>
        <h1>Audit log</h1>
        <p class="subtitle">Every change to projects, releases, databases, scripts and users, newest first.</p>
      </div>
    </header>

    <div class="filters">
      <mat-form-field subscriptSizing="dynamic" class="filter-search">
        <mat-icon matPrefix>search</mat-icon>
        <mat-label>User or item name</mat-label>
        <input matInput [ngModel]="search()" (ngModelChange)="onSearch($event)" />
      </mat-form-field>
      <mat-form-field subscriptSizing="dynamic">
        <mat-label>Item type</mat-label>
        <mat-select [ngModel]="entityType()" (ngModelChange)="setFilter(entityType, $event)">
          <mat-option [value]="null">All</mat-option>
          @for (type of entityTypes; track type.value) {
            <mat-option [value]="type.value">{{ type.label }}</mat-option>
          }
        </mat-select>
      </mat-form-field>
      <mat-form-field subscriptSizing="dynamic">
        <mat-label>Action</mat-label>
        <mat-select [ngModel]="action()" (ngModelChange)="setFilter(action, $event)">
          <mat-option [value]="null">All</mat-option>
          @for (option of actions; track option) {
            <mat-option [value]="option">{{ option }}</mat-option>
          }
        </mat-select>
      </mat-form-field>
      <mat-form-field subscriptSizing="dynamic">
        <mat-label>From</mat-label>
        <mat-select [ngModel]="source()" (ngModelChange)="setFilter(source, $event)">
          <mat-option [value]="null">Anywhere</mat-option>
          @for (option of sources; track option) {
            <mat-option [value]="option">{{ sourceLabel(option) }}</mat-option>
          }
        </mat-select>
      </mat-form-field>
    </div>

    <table mat-table [dataSource]="entries()" class="audit-table">
      <ng-container matColumnDef="at">
        <th mat-header-cell *matHeaderCellDef>When</th>
        <td mat-cell *matCellDef="let entry" class="nowrap">{{ entry.at | date: 'medium' }}</td>
      </ng-container>
      <ng-container matColumnDef="actor">
        <th mat-header-cell *matHeaderCellDef>Who</th>
        <td mat-cell *matCellDef="let entry">
          {{ entry.actor }}
          <div class="secondary">{{ sourceLabel(entry.source) }}</div>
        </td>
      </ng-container>
      <ng-container matColumnDef="action">
        <th mat-header-cell *matHeaderCellDef>Action</th>
        <td mat-cell *matCellDef="let entry"><span class="action" [class]="entry.action">{{ entry.action }}</span></td>
      </ng-container>
      <ng-container matColumnDef="item">
        <th mat-header-cell *matHeaderCellDef>Item</th>
        <td mat-cell *matCellDef="let entry">
          {{ entry.entityName || '(unnamed)' }}
          <div class="secondary">{{ typeLabel(entry.entityType) }}</div>
        </td>
      </ng-container>
      <ng-container matColumnDef="changed">
        <th mat-header-cell *matHeaderCellDef>Changed</th>
        <td mat-cell *matCellDef="let entry" class="secondary">{{ changedLabel(entry) }}</td>
      </ng-container>
      <tr mat-header-row *matHeaderRowDef="columns"></tr>
      <tr mat-row *matRowDef="let row; columns: columns"></tr>
      <tr class="mat-row" *matNoDataRow>
        <td class="mat-cell no-data" [attr.colspan]="columns.length">No changes match these filters.</td>
      </tr>
    </table>
    <mat-paginator
      [length]="totalCount()"
      [pageIndex]="pageIndex()"
      [pageSize]="pageSize()"
      [pageSizeOptions]="[25, 50, 100, 200]"
      (page)="onPage($event)"
      aria-label="Audit log pages"
    />
  `,
  styles: `
    .filters { display: flex; flex-wrap: wrap; gap: 12px; margin-bottom: 16px; }
    .filters mat-form-field { width: 170px; }
    .filters .filter-search { width: min(320px, 100%); }
    .audit-table { width: 100%; }
    .nowrap { white-space: nowrap; }
    .secondary { font-size: 12px; color: var(--mat-sys-on-surface-variant); }
    .action { font-size: 12px; font-weight: 500; padding: 2px 10px; border-radius: 999px;
      background: var(--mat-sys-secondary-container); color: var(--mat-sys-on-secondary-container); }
    .action.Created { background: var(--mat-sys-primary-container); color: var(--mat-sys-on-primary-container); }
    .action.Deleted { background: var(--mat-sys-error-container); color: var(--mat-sys-on-error-container); }
    .no-data { padding: 24px 16px; color: var(--mat-sys-on-surface-variant); }
  `
})
export class AuditPage implements OnInit {
  private readonly adminApi = inject(AdminApi);
  private readonly notify = inject(NotifyService);
  private searchTimer?: ReturnType<typeof setTimeout>;

  protected readonly columns = ['at', 'actor', 'action', 'item', 'changed'];
  protected readonly entityTypes = entityTypes;
  protected readonly actions = actions;
  protected readonly sources = changeSources;

  protected readonly search = signal('');
  protected readonly entityType = signal<string | null>(null);
  protected readonly action = signal<AuditAction | null>(null);
  protected readonly source = signal<ChangeSource | null>(null);
  protected readonly pageIndex = signal(0);
  protected readonly pageSize = signal(50);

  protected readonly entries = signal<AuditLogEntry[]>([]);
  protected readonly totalCount = signal(0);

  ngOnInit(): void {
    this.load();
  }

  protected sourceLabel(source: ChangeSource): string {
    return changeSourceLabel(source);
  }

  protected typeLabel(entityType: string): string {
    return entityTypes.find((t) => t.value === entityType)?.label ?? entityType;
  }

  protected changedLabel(entry: AuditLogEntry): string {
    if (entry.action !== 'Updated') {
      return '';
    }
    return entry.changed.map((field) => fieldLabels[field] ?? field).join(', ');
  }

  protected onSearch(term: string): void {
    this.search.set(term);
    clearTimeout(this.searchTimer);
    this.searchTimer = setTimeout(() => this.reload(), searchDelayMs);
  }

  protected setFilter<T>(filter: { set(value: T): void }, value: T): void {
    filter.set(value);
    this.reload();
  }

  protected onPage(event: PageEvent): void {
    this.pageIndex.set(event.pageIndex);
    this.pageSize.set(event.pageSize);
    this.load();
  }

  /** Filters changed: start again at the first page. */
  private reload(): void {
    this.pageIndex.set(0);
    this.load();
  }

  private async load(): Promise<void> {
    const request: AuditLogRequest = {
      search: this.search() || null,
      entityType: this.entityType(),
      action: this.action() ?? undefined,
      source: this.source() ?? undefined,
      page: this.pageIndex() + 1,
      pageSize: this.pageSize()
    };
    await this.notify.attempt(async () => {
      const page = await this.adminApi.getAuditLog(request);
      this.entries.set(page.items);
      this.totalCount.set(page.totalCount);
    });
  }
}
