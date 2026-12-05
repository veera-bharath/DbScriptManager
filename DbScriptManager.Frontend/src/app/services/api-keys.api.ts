import { Injectable, inject } from '@angular/core';
import { ApiClient } from '../core/api/api-client';
import { ApiKeySummary, CreatedApiKey } from '../core/api/api-types';

/** The signed-in user's personal API keys (for MCP clients such as Claude Code). */
@Injectable({ providedIn: 'root' })
export class ApiKeysApi {
  private readonly api = inject(ApiClient);

  getMine(): Promise<ApiKeySummary[]> {
    return this.api.call('ApiKeys/GetMyApiKeys');
  }

  /** The full key is only in this response. */
  create(name: string, expiresInDays: number | null): Promise<CreatedApiKey> {
    return this.api.call('ApiKeys/CreateApiKey', { name, expiresInDays });
  }

  revoke(id: string): Promise<boolean> {
    return this.api.call('ApiKeys/RevokeApiKey', { id });
  }
}
