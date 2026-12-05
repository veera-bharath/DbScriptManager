import { Injectable, inject } from '@angular/core';
import { ApiClient } from '../core/api/api-client';
import { Bundle, DatabaseDetails, DatabaseSummary } from '../core/api/api-types';
import { NameAndDescription } from './projects.api';

@Injectable({ providedIn: 'root' })
export class DatabasesApi {
  private readonly api = inject(ApiClient);

  getByRelease(releaseId: string): Promise<DatabaseSummary[]> {
    return this.api.call('Databases/GetDatabasesByRelease', { id: releaseId });
  }

  getById(id: string): Promise<DatabaseDetails> {
    return this.api.call('Databases/GetDatabaseById', { id });
  }

  create(releaseId: string, values: NameAndDescription): Promise<DatabaseDetails> {
    return this.api.call('Databases/CreateDatabase', { releaseId, ...values });
  }

  update(database: DatabaseDetails, values: NameAndDescription): Promise<DatabaseDetails> {
    return this.api.call('Databases/UpdateDatabase', { id: database.id, version: database.audit.version, ...values });
  }

  delete(id: string): Promise<boolean> {
    return this.api.call('Databases/DeleteDatabase', { id });
  }

  /** All scripts in order, joined into one .sql file with the standard delimiters. */
  getBundle(databaseId: string, environment = ''): Promise<Bundle> {
    return this.api.call('Databases/GetBundle', { databaseId, environment });
  }
}
