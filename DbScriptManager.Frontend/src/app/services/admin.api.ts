import { Injectable, inject } from '@angular/core';
import { ApiClient } from '../core/api/api-client';
import {
  AuditLogPage,
  AuditLogRequest,
  CreateUserRequest,
  ImportResult,
  LegacyBackupRequest,
  UpdateUserRequest,
  UserDetails
} from '../core/api/api-types';

/** Admin-only endpoints: user management, legacy import and the audit log. */
@Injectable({ providedIn: 'root' })
export class AdminApi {
  private readonly api = inject(ApiClient);

  getUsers(): Promise<UserDetails[]> {
    return this.api.call('Users/GetAllUsers');
  }

  createUser(request: CreateUserRequest): Promise<UserDetails> {
    return this.api.call('Users/CreateUser', request);
  }

  updateUser(request: UpdateUserRequest): Promise<UserDetails> {
    return this.api.call('Users/UpdateUser', request);
  }

  resetPassword(id: string, temporaryPassword: string): Promise<boolean> {
    return this.api.call('Users/ResetPassword', { id, temporaryPassword });
  }

  importLegacyBackup(backup: LegacyBackupRequest): Promise<ImportResult> {
    return this.api.call('Imports/ImportLegacyBackup', backup);
  }

  /** One page of the audit log, newest first. */
  getAuditLog(request: AuditLogRequest): Promise<AuditLogPage> {
    return this.api.call('AuditLog/GetAuditLog', request);
  }
}
