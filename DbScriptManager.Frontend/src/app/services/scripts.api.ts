import { Injectable, inject } from '@angular/core';
import { ApiClient } from '../core/api/api-client';
import { ScriptDetails, ScriptRevision, ScriptRevisionDetails, ScriptSummary } from '../core/api/api-types';

export interface ScriptValues {
  name: string;
  description: string;
  content: string;
}

@Injectable({ providedIn: 'root' })
export class ScriptsApi {
  private readonly api = inject(ApiClient);

  getByDatabase(databaseId: string): Promise<ScriptSummary[]> {
    return this.api.call('Scripts/GetScriptsByDatabase', { id: databaseId });
  }

  getById(id: string): Promise<ScriptDetails> {
    return this.api.call('Scripts/GetScriptById', { id });
  }

  create(databaseId: string, values: ScriptValues): Promise<ScriptDetails> {
    return this.api.call('Scripts/CreateScript', { databaseId, ...values });
  }

  update(script: ScriptDetails, values: ScriptValues): Promise<ScriptDetails> {
    return this.api.call('Scripts/UpdateScript', { id: script.id, version: script.audit.version, ...values });
  }

  delete(id: string): Promise<boolean> {
    return this.api.call('Scripts/DeleteScript', { id });
  }

  /** The list must contain every script of the database exactly once. */
  reorder(databaseId: string, scriptIds: string[]): Promise<ScriptSummary[]> {
    return this.api.call('Scripts/ReorderScripts', { databaseId, scriptIds });
  }

  /** Saved versions, newest first, without their SQL. */
  getHistory(scriptId: string): Promise<ScriptRevision[]> {
    return this.api.call('Scripts/GetScriptHistory', { id: scriptId });
  }

  getRevision(scriptId: string, revisionNumber: number): Promise<ScriptRevisionDetails> {
    return this.api.call('Scripts/GetScriptRevision', { scriptId, revisionNumber });
  }

  /** Makes a saved version current again; `script` must be the version the user is looking at. */
  restoreRevision(script: ScriptDetails, revisionNumber: number): Promise<ScriptDetails> {
    return this.api.call('Scripts/RestoreScriptRevision', {
      scriptId: script.id,
      revisionNumber,
      version: script.audit.version
    });
  }
}
