// Friendly names for the types generated from the API's Swagger document (schema.d.ts).
// Regenerate with: npm run api:fetch && npm run api:types
import type { components } from './schema';

type Schemas = components['schemas'];

export type ReleaseStatus = Schemas['ReleaseStatus'];
export type UserRole = Schemas['UserRole'];
export type AuditAction = Schemas['AuditAction'];
export type ChangeSource = Schemas['ChangeSource'];

export type AuditInfo = Schemas['AuditInfoResponse'];
export type AuthResponse = Schemas['AuthResponse'];
export type UserProfile = Schemas['UserProfileResponse'];
export type UserDetails = Schemas['UserResponse'];

/** What the signed-in user may do in a project (on projects, releases and databases). */
export type ProjectAccess = Schemas['ProjectAccessResponse'];
export type ProjectPermissionRequest = Schemas['ProjectPermissionRequest'];
/** One project in the user screen's "Project access" list. */
export type ProjectPermission = ProjectPermissionRequest & { projectName: string };

export type ProjectSummary = Schemas['ProjectSummaryResponse'];
export type ProjectDetails = Schemas['ProjectResponse'];
export type ReleaseSummary = Schemas['ReleaseSummaryResponse'];
export type ReleaseDetails = Schemas['ReleaseResponse'];
export type DatabaseSummary = Schemas['DatabaseSummaryResponse'];
export type DatabaseDetails = Schemas['DatabaseResponse'];
export type ScriptSummary = Schemas['ScriptSummaryResponse'];
export type ScriptDetails = Schemas['ScriptResponse'];
export type Bundle = Schemas['BundleResponse'];
export type ImportResult = Schemas['ImportResultResponse'];
export type ApiKeySummary = Schemas['ApiKeyResponse'];
export type CreatedApiKey = Schemas['CreatedApiKeyResponse'];
export type ScriptRevision = Schemas['ScriptRevisionResponse'];
export type ScriptRevisionDetails = Schemas['ScriptRevisionDetailResponse'];
export type AuditLogEntry = Schemas['AuditLogEntryResponse'];
export type AuditLogPage = Schemas['AuditLogPageResponse'];

export type CreateUserRequest = Schemas['CreateUserRequest'];
export type UpdateUserRequest = Schemas['UpdateUserRequest'];
export type LegacyBackupRequest = Schemas['LegacyBackupRequest'];
export type AuditLogRequest = Schemas['AuditLogRequest'];

/** Envelope around every API reply. */
export interface ResponseModel<T> {
  success: boolean;
  message: string;
  responseCode: number;
  output?: T;
  errorId?: string | null;
  errors?: Record<string, string[]> | null;
}
