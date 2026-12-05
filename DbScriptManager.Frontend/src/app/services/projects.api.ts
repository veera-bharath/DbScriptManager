import { Injectable, inject } from '@angular/core';
import { ApiClient } from '../core/api/api-client';
import { ProjectDetails, ProjectSummary } from '../core/api/api-types';

export interface NameAndDescription {
  name: string;
  description: string;
}

@Injectable({ providedIn: 'root' })
export class ProjectsApi {
  private readonly api = inject(ApiClient);

  getAll(search = ''): Promise<ProjectSummary[]> {
    return this.api.call('Projects/GetAllProjects', { search });
  }

  getById(id: string): Promise<ProjectDetails> {
    return this.api.call('Projects/GetProjectById', { id });
  }

  create(values: NameAndDescription): Promise<ProjectDetails> {
    return this.api.call('Projects/CreateProject', values);
  }

  update(project: ProjectDetails, values: NameAndDescription): Promise<ProjectDetails> {
    return this.api.call('Projects/UpdateProject', { id: project.id, version: project.audit.version, ...values });
  }

  delete(id: string): Promise<boolean> {
    return this.api.call('Projects/DeleteProject', { id });
  }
}
