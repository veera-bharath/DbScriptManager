import { Injectable, inject } from '@angular/core';
import { ApiClient } from '../core/api/api-client';
import { ReleaseDetails, ReleaseSummary } from '../core/api/api-types';
import { NameAndDescription } from './projects.api';

@Injectable({ providedIn: 'root' })
export class ReleasesApi {
  private readonly api = inject(ApiClient);

  getByProject(projectId: string): Promise<ReleaseSummary[]> {
    return this.api.call('Releases/GetReleasesByProject', { id: projectId });
  }

  getById(id: string): Promise<ReleaseDetails> {
    return this.api.call('Releases/GetReleaseById', { id });
  }

  create(projectId: string, values: NameAndDescription): Promise<ReleaseDetails> {
    return this.api.call('Releases/CreateRelease', { projectId, ...values });
  }

  update(release: ReleaseDetails, values: NameAndDescription): Promise<ReleaseDetails> {
    return this.api.call('Releases/UpdateRelease', { id: release.id, version: release.audit.version, ...values });
  }

  delete(id: string): Promise<boolean> {
    return this.api.call('Releases/DeleteRelease', { id });
  }

  complete(id: string): Promise<ReleaseDetails> {
    return this.api.call('Releases/CompleteRelease', { id });
  }

  reopen(id: string): Promise<ReleaseDetails> {
    return this.api.call('Releases/ReopenRelease', { id });
  }
}
