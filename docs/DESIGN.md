# DbScriptManager Enterprise — Design

Status: Draft · 2026-11-27

## 1. Goal

**Scope:** internal development tool, hosted on the team's local test servers. It **stores and organizes** SQL scripts per project and release. It never connects to or runs anything against the projects' actual databases. Script content is just text to this app.

Rebuild the browser-only DbScriptManager (IndexedDB, vanilla JS) as a multi-user application:

- **.NET 10 Web API**: the only component that holds business rules and talks to the database.
- **Angular frontend**: same workflow as today (Project → Release → Database → ordered Scripts).
- **SQL Server**: shared, durable storage with history.
- **MCP server**: lets an LLM (Claude Code, Claude Desktop, Copilot, etc.) read, create, update and reorder scripts with the same rules and permissions as a human user.

What carries over from the current app: the four-level hierarchy, drag-and-drop ordering, the combined `Start/End` delimiter format, the `<project> <release> <db> <env>.sql` file name, and JSON backup (now also an import path for existing IndexedDB data).

## 2. Architecture

```
 ┌──────────────┐      HTTPS/JSON       ┌───────────────────────────────────────────┐
 │ Angular SPA  │ ───────────────────▶  │  DbScriptManager.Api  (ASP.NET Core 10)   │
 └──────────────┘   POST /v1/*          │                                           │
                                        │   Controllers (V1)      MCP endpoint /mcp │
 ┌──────────────┐   Streamable HTTP     │        │                      │           │
 │ LLM client   │ ───────────────────▶  │        └──────────┬───────────┘           │
 │ (MCP host)   │   /mcp                │           Application layer               │
 └──────────────┘                       │      (use cases, validation, rules)       │
                                        │                   │                       │
                                        │           Infrastructure (EF Core 10)     │
                                        └───────────────────┼───────────────────────┘
                                                            ▼
                                                   ┌─────────────────┐
                                                   │  SQL Server     │
                                                   └─────────────────┘
```

### Key decision: MCP is a second "front door" to the same Application layer

REST endpoints and MCP tools are both thin adapters over the same Application services. Neither contains business logic.

- **Why:** ordering, cascade, validation, auditing and authorization are written once. An LLM cannot do anything a user with the same role could not do, and every change it makes shows up in the same history.
- **Hosting:** the MCP tools live in their own project (`DbScriptManager.Mcp`), but the API host mounts them at `/mcp` using the official C# SDK (`ModelContextProtocol.AspNetCore`, Streamable HTTP transport). That gives one deployment, one auth setup and one connection string. If MCP ever needs to scale or be secured separately, the same project can be hosted on its own without code changes.
- **Rejected alternative:** a standalone MCP process that calls the REST API over HTTP. It adds a network hop, a second auth handshake and a second deployable, and gives nothing in return at this size.
- **Rejected alternative:** a stdio MCP server with its own DB connection. Every developer machine would need DB credentials, and the API's rules could be bypassed.

## 3. Solution layout

Clean Architecture layered solution: flat projects at the root, separated into domain, application, infrastructure, and API layers.

```
DbScriptManager/
├── DbScriptManager.sln
├── DbScriptManager.SharedKernel/        # Model/Request (DataAnnotations), Model/Response, ResponseModel, Shared/ enums + field limits
├── DbScriptManager.Domain/              # Common/ (BaseEntity, AuditableWithBaseEntity), Constants/GeneralConstants, Entities/, Exception/Domain*Exception
├── DbScriptManager.Application/         # Common/Interface (IUnitOfWork, IRepository, ICurrentUserService…), Common/Class,
│                                        # Configuration/, Profiles/MappingProfile, Services/<Feature>/I…Services + …Services
├── DbScriptManager.Infrastructure/      # Persistence/ApplicationDBContext, Persistence/Configuration (EFRepository, UnitOfWork,
│                                        # entity configs, audit interceptor), Persistence/Migrations, Identity/, Security/
├── DbScriptManager.Api/                 # Controllers/V1, Registrations/ (auto-discovered), ExceptionHandling/, Class/, Services/
│                                        # serves the built Angular app from wwwroot
├── DbScriptManager.Frontend/            # Angular workspace (builds into DbScriptManager.Api/wwwroot)
├── DbScriptManager.Application.Tests/   # service tests: Moq + in-memory IUnitOfWork
├── DbScriptManager.Api.IntegrationTests/# real API against a throwaway LocalDB database per test class
├── (phase 3) DbScriptManager.Mcp/       # MCP tool classes (adapters → Application services)
├── docs/DESIGN.md
└── legacy/                              # original HTML/JS app
```

Dependencies: `SharedKernel ← all`, `Domain ← Application ← Infrastructure`, `Api → Application + Infrastructure`.

Key architectural conventions:
- **Startup:** `Program.cs` calls `RegisterServices` / `RegisterPipelineComponents`, which run every `IWebApplicationBuilderRegistration` / `IWebApplicationRegistration` in `Registrations/`. The pipeline order lives in one place, `MvcWebAppRegistration`.
- **Services:** every public class in Application whose name ends with `Services` is registered against its `I…Services` interface (Scoped unless `[DependencyInjectionType]` says otherwise).
- **Data access:** services use `IUnitOfWork.GetRepository<T>()` (`Table` / `TableNoTracking` / `Add`) and `SaveAsync`.
- **Validation:** DataAnnotations on the SharedKernel request classes, checked by `ValidateModelAttribute` in MVC and again by the services (`RequestValidation.Validate`), so MCP callers get the same rules.
- **Errors:** domain exceptions (`DomainBadRequestsException`, `DomainNotFoundException`, `DomainConflictException`, `DomainUnauthorizedException`) are turned into `ResponseModel` failures by `AppExceptionHandler`.
- **Mapping & assertions:** plain mapping in `Profiles/MappingProfile.cs` (no AutoMapper) and standard xUnit assertions (no FluentAssertions).

## 4. Data model (SQL Server)

| Table | Columns (besides audit columns) | Constraints |
|---|---|---|
| `Projects` | `Id uniqueidentifier`, `Name nvarchar(200)`, `Description nvarchar(2000)` | unique `Name` among non-deleted rows |
| `Releases` | `Id`, `ProjectId`, `Name`, `Description`, `Status` (Draft / Completed), `CompletedAt?`, `CompletedBy?` | FK → Projects; unique (`ProjectId`, `Name`) |
| `TargetDatabases` | `Id`, `ReleaseId`, `Name`, `Description` | FK → Releases; unique (`ReleaseId`, `Name`) |
| `Scripts` | `Id`, `TargetDatabaseId`, `Name`, `Description`, `Content nvarchar(max)`, `SortOrder int` | FK → TargetDatabases; index (`TargetDatabaseId`, `SortOrder`) |
| `ScriptRevisions` | `Id`, `ScriptId`, `RevisionNumber`, `Name`, `Content`, `Description`, `ChangedBy`, `ChangedAt`, `ChangeSource` (Ui / Api / Mcp), `RestoredFromRevision?` | FK → Scripts; unique (`ScriptId`, `RevisionNumber`) |
| `AuditLog` | `Id`, `EntityType`, `EntityId`, `EntityName` (name at the time of the change), `Action`, `Actor`, `Source`, `At`, `Details nvarchar(max)` (JSON: names of changed fields, never values) | append-only; index on `At` |
| `Users` | `Id`, `UserName`, `DisplayName`, `PasswordHash`, `Role` (User / ReleaseManager / Admin), `IsActive`, `MustChangePassword`, `FailedLoginCount`, `LockoutEndsAt` | unique `UserName` |
| `RefreshTokens` | `Id`, `UserId`, `TokenHash`, `ExpiresAt`, `RevokedAt`, `ReplacedById` | FK → Users; unique `TokenHash` |
| `ApiKeys` | `Id`, `UserId`, `Name` (e.g. "Claude Code – laptop"), `Prefix` (first 12 chars, for display), `KeyHash`, `CreatedAt`, `LastUsedAt`, `ExpiresAt?`, `RevokedAt` | FK → Users; unique `KeyHash` |
| `ProjectPermissions` | `Id`, `UserId`, `ProjectId`, `CanCreate`, `CanRead`, `CanUpdate`, `CanDelete` | FK → Users, Projects; unique (`UserId`, `ProjectId`); rows are never deleted (removing access clears the flags, so the audit log keeps every change) |

Every auditable entity (Projects, Releases, TargetDatabases, Scripts, Users, ProjectPermissions) has: `Created`, `CreatedBy`, `Modified`, `ModifiedBy`, `IsDeleted`, `RowVersion rowversion`. Users also have `SecurityStamp`, which changes on password, role or active-state changes and is checked on every request. Keys are `ID uniqueidentifier` (version-7 GUIDs); the AuditLog key is a GUID too.

Design choices:

- **"TargetDatabase"** is used instead of "Database" so the name doesn't clash with EF Core / `System.Data` types or confuse readers.
- **Soft delete** (`IsDeleted` + EF global query filter), cascading down the hierarchy in the Application layer. Deleted rows stay in the database, so a mistaken delete (by a person or an LLM) can be recovered; there is no undelete screen yet, so for now that means a SQL update by an admin.
- **`RowVersion`** gives optimistic concurrency. Every response includes it as `audit.version`; updates send it back in the body (the same works for MCP tools). A stale version returns 409. Two users (or a user and an LLM) can't silently overwrite each other.
- **Script revisions** are written on every content or name change. The UI can show a diff, and MCP edits are attributed (`ChangeSource = Mcp`, `ChangedBy = user + client name`).
- **Completed releases** reject all writes to their databases and scripts (edit, add, delete, reorder, rename, revision restore), and the release itself can't be renamed or deleted. This freezes what was actually deployed. The check lives in one place (`Release.EnsureEditable()` in the Domain, called by the Application services), so UI, REST and MCP all hit it.
- **`SortOrder`** is renumbered 1..n in a single transaction on reorder, insert and delete, the same way the current `reorderScripts` works.

EF Core 10 code-first migrations. On a dev machine the API applies them at startup. On the test server they're applied as part of deploying a new version (see §9).

## 5. API (`/v1/<Controller>/<Action>`, POST-action style)

Every endpoint is a **POST** with a JSON body, routed `v{version}/[controller]/[action]` (Asp.Versioning). Every reply is a `ResponseModel`:

```json
{ "success": true, "message": "Success", "responseCode": 200, "output": { … }, "errorId": null, "errors": null }
```

Failures use the same envelope with the HTTP status mirrored in `responseCode`: 400 (with field `errors`), 401, 403, 404, 409 (duplicate name, stale version, completed release), 429, 500 (with a correlation `errorId`, details only in the log).

| Controller | Actions |
|---|---|
| `Auth` | `Login`, `Refresh` (uses the refresh cookie; rotates it), `Logout` (anonymous), `ChangePassword`, `GetProfile` (also allowed with a temporary password) |
| `Projects` | `GetAllProjects {search}`, `GetProjectById {id}`, `CreateProject`, `UpdateProject`, `DeleteProject {id}` |
| `Releases` | `GetReleasesByProject {id}`, `GetReleaseById`, `CreateRelease`, `UpdateRelease`, `DeleteRelease`, `CompleteRelease` / `ReopenRelease` (ReleaseManager or Admin) |
| `Databases` | `GetDatabasesByRelease {id}`, `GetDatabaseById`, `CreateDatabase`, `UpdateDatabase`, `DeleteDatabase`, `GetBundle {databaseId, environment}` → `{fileName, content}` |
| `Scripts` | `GetScriptsByDatabase {id}` (no SQL), `GetScriptById`, `CreateScript {…, position?}`, `UpdateScript`, `DeleteScript`, `ReorderScripts {databaseId, scriptIds}`, `GetScriptHistory {id}`, `GetScriptRevision {scriptId, revisionNumber}`, `RestoreScriptRevision {scriptId, revisionNumber, version}` (saved as a new revision) |
| `AuditLog` (Admin) | `GetAuditLog {search?, entityType?, action?, source?, from?, to?, page, pageSize ≤ 200}` → `{items, totalCount}`, newest first |
| `ApiKeys` (password sign-in only) | `GetMyApiKeys`, `CreateApiKey {name, expiresInDays?}` (returns the key once), `RevokeApiKey {id}` |
| `Users` (Admin) | `GetAllUsers` (with each user's `projectPermissions`), `CreateUser`, `UpdateUser` (`projectPermissions`: the full list; omitted = unchanged), `ResetPassword` |
| `Imports` (Admin) | `ImportLegacyBackup` (the original app's JSON export; additive, skips existing project names) |


Conventions:
- Updates carry the `audit.version` the client last read; a stale version is 409.
- Swagger (Swashbuckle) at `/swagger` in Development. Non-nullable properties are marked required so the generated TypeScript types are precise.
- Every endpoint requires a signed-in user with their own password unless marked otherwise (default + fallback authorization policy).
- `ScriptBundleFormatter` moved from `exporter.js` into the Application layer, so UI, API and (later) MCP produce byte-identical output.

## 6. MCP server

Transport: Streamable HTTP at `/mcp`, **stateless** (no server-side sessions, so nothing breaks when IIS recycles the app pool). SDK: `ModelContextProtocol.AspNetCore` 2.4. Tools are `[McpServerTool]` methods on `BrowseTools`, `EditTools` and `DeleteTools` in `DbScriptManager.Mcp`. They call the same Application services as the controllers, so validation, completed-release freezing, versions, revisions and the audit log all apply. The server sends instructions on `initialize` that explain the hierarchy, versions and completed releases to the LLM.

Domain errors (not found, wrong name, stale version, completed release, invalid input) are returned to the LLM as tool errors with the real message (`ToolCall` turns them into `McpException`), so it can correct itself. For example, `find` with an unknown name lists the names that exist.

### Tools

| Tool | Kind | Purpose |
|---|---|---|
| `list_projects` | read | ids, names, release counts |
| `list_releases(projectId)` | read | includes status (Draft / Completed) |
| `list_databases(releaseId)` | read | |
| `list_scripts(databaseId)` | read | ordered; name, description, line count; **no content** (keeps context small) |
| `get_script(scriptId)` | read | full content + `version` token |
| `find(path)` | read | resolves `"Project/Release/Database[/Script]"` to ids, so the LLM can work with names users actually say |
| `search_scripts(query, projectId?)` | read | |
| `get_bundle(databaseId, environment?)` | read | the combined SQL file |
| `get_script_history(scriptId)` | read | |
| `get_script_revision(scriptId, revisionNumber)` | read | one saved version with its SQL |
| `create_project` / `create_release` / `create_database` | write | |
| `create_script(databaseId, name, content, description?, position?)` | write | |
| `update_script(scriptId, version, name?, content?, description?)` | write | `version` required → conflicts are reported, not overwritten |
| `restore_script_revision(scriptId, revisionNumber, version)` | write | undo an edit; saved as a new version |
| `reorder_scripts(databaseId, scriptIds[])` | write | |
| `move_script(scriptId, position)` | write | convenience for "put X before Y" |
| `delete_script` / `delete_database` / `delete_release` | write, destructive | soft delete; annotated `Destructive = true` so the MCP host asks the user |

All read tools carry `ReadOnly = true`; writes return the updated entity, so the LLM doesn't need a follow-up read. JSON output uses enum names ("Completed"), not numbers.

### Not built (possible later)
- Resource template `script://{scriptId}` for attaching a script as context.
- Prompts: `review_release_scripts` (check ordering, missing rollbacks, non-idempotent DDL) and `draft_migration_script`.

### Safety
- `/mcp` requires sign-in. MCP clients use a personal API key (`X-Api-Key`, see §8.2) and act as its owner, with the owner's role.
- Delete tools are marked destructive, so the MCP client asks before running them. Deletes are soft: the rows stay in the database (no undelete screen yet). Config flag `Mcp:AllowDestructiveTools` (default `true`) removes them from the tool list.
- Completed releases are read-only for MCP, as for everyone else. There are deliberately **no** complete/reopen tools: finishing a release is a human decision made in the UI.
- Every change is recorded with the key owner's name and `ChangeSource = Mcp` (any request under `/mcp`) in script revisions and the audit log.
- `get_bundle` output is capped at 200,000 characters with a truncation note; individual scripts remain readable with `get_script`.

Connecting Claude Code:
`claude mcp add --transport http dbscripts https://<test-server>:<port>/mcp --header "X-Api-Key: <your key>"`

## 7. Angular frontend

- Angular 22 (in `DbScriptManager.Frontend`). Runs on Node 24+ (see §11). Standalone components, signals, built-in control flow, zoneless change detection, Vitest unit tests.
- UI kit: **Angular Material 3 + CDK**. CDK `DragDrop` replaces the hand-written drag-and-drop. Icons come from the self-hosted Material Symbols font, with no CDN, so the app works on the internal network.
- SQL editing: **CodeMirror 6** (SQL highlighting, line numbers, one-dark theme in dark mode). It was chosen over Monaco because it bundles cleanly without web-worker/asset setup.
- API types are **generated** from the Swagger document with `openapi-typescript` (`npm run api:fetch && npm run api:types` → `src/app/core/api/schema.d.ts`). Thin hand-written wrappers per controller (`services/*.api.ts`) call `ApiClient.call(action, body)`, which unwraps `ResponseModel.output` or throws `ApiError` with the server message and field errors.
- Auth: login page → JWT access token kept **in memory** (not localStorage). A functional HTTP interceptor adds `Authorization: Bearer …` and `X-Client: web`; on a 401 it calls `Auth/Refresh` once (concurrent callers share one refresh) and retries. Route guards send signed-out users to `/login` and temporary-password users to `/change-password`. A refresh at app start restores the session after a page reload.
- User menu: change password, API keys, (Admin) users, audit log and legacy import.
- **Script history** (viewer → History): versions newest first with who/when/from where (Web app, API, AI assistant). For the selected version it shows either what that version changed (diff with the one before) or how it differs from the current script, side by side with CodeMirror `@codemirror/merge`, including name and description changes. **Restore** (Draft releases only) asks for confirmation and saves the old content as a new version.
- **Release completion:** on the release page, users with ReleaseManager or Admin see a **Complete** button while the release is Draft. It opens a confirmation dialog ("Scripts in this release can no longer be changed"), then marks the release Completed. A Completed release shows a badge ("Completed by X on date"), all edit/add/delete/reorder controls are hidden, and copy/download still work. The same users see a **Reopen** button on a Completed release, also with confirmation. Other users see only the status.
- State: signals inside each page component; NgRx isn't needed at this size.

Routes (pages load lazily; breadcrumbs come from the parent names in each detail response):
```
/login
/change-password
/                            ← projects (search)
/projects/:projectId         ← releases
/releases/:releaseId         ← databases, Complete / Reopen
/databases/:databaseId       ← scripts: drag reorder, view, add/edit/delete, copy all, download
/admin/users                 ← Admin
/admin/import                ← Admin: legacy JSON backup
/admin/audit                 ← Admin: audit log (filters: name/user, item type, action, source; paged)
/account/api-keys            ← personal API keys for AI assistants
```
Folders: `core/` (api client + generated types, auth service/interceptor/guards, notifications, theme), `services/` (one wrapper per API controller), `shared/` (breadcrumbs, dialogs, SQL editor, SQL diff, status chip), `layout/` (shell), `features/{auth,projects,releases,scripts,admin,account}/`.

Keep from the current UI: dark/light theme toggle, breadcrumbs, always-visible script descriptions, copy-all and download with environment prompt.

## 8. Security and identity

This is an internal tool on the team network, storing script text only. The app never runs SQL against project databases, so the risk is low. Identity is mainly needed so history shows **who** changed what.

Two ways in, both ending in the same `ClaimsPrincipal` (user id, user name, role), so endpoints, MCP tools and auditing don't care which one was used:

### 8.1 Application login: JWT
- **Accounts** live in the app's own `Users` table. There's no self-registration: an admin creates users with a temporary password, and the user must change it on first login. On first startup, if there are no users, an admin is created from configuration (`Auth:BootstrapAdmin`) and must change the password.
- **Passwords** are hashed with ASP.NET Core's `PasswordHasher<T>` (PBKDF2). A minimum length is enforced. After 5 failed attempts the account is locked for 15 minutes.
- **Access token:** JWT signed with HS256, valid for **30 minutes**. Claims: `sub` (user id), `name`, `role`, `jti`. Issued by `JwtTokenService` in Infrastructure and validated by the standard `JwtBearer` handler (issuer, audience, lifetime, signing key; clock skew 1 min).
- **Refresh token:** random 256-bit value, valid for **7 days**, sent as an `HttpOnly; Secure; SameSite=Strict` cookie scoped to `/v1/Auth`. Only its SHA-256 hash is stored. It's **rotated** on every refresh, and reuse of an already-rotated token revokes the whole chain (stolen-token detection). Logout, password change and deactivation revoke the user's refresh tokens.
- Because the API serves the Angular app from the same origin, the cookie works without CORS. In `ng serve` dev mode the dev-server proxy keeps it same-origin too.
- **Signing key:** at least 32 random bytes, from configuration (user-secrets on dev machines, an IIS environment variable on the test server; see §9). Never committed. Rotating it signs everyone out, which is acceptable.

### 8.2 MCP: personal API keys
- MCP clients such as Claude Code can't go through an interactive login, but they can send a header. Each user creates keys on the **API keys** page (`/account/api-keys`, user menu): a name and an expiry (30/90/365 days or never). The key looks like `dsm_<random 32 bytes, base64url>` and is shown **once**, together with the ready-made `claude mcp add` command. Only its SHA-256 hash and the first 12 characters (for telling keys apart) are stored.
- `ApiKeyAuthenticationHandler` (Infrastructure) reads `X-Api-Key` and asks `IApiKeyAuthenticationServices` for the owner. That rejects unknown, revoked or expired keys and inactive users, and records `LastUsedAt` at most every 5 minutes. The principal gets the same claims as a JWT login (`UserClaims.For`), so roles and the temporary-password rule apply unchanged.
- A policy scheme picks the handler per request: `X-Api-Key` header present → API key; otherwise → JWT bearer. `/mcp` and all controllers accept both, so scripts can use a key too.
- The `ApiKeys` controller accepts **only** a password sign-in (JWT), so a leaked key can't be used to create more keys. Users can only list and revoke their own keys.
- The owner is looked up on every request: revoking a key or deactivating the user takes effect immediately.

### 8.3 Authorization
- Three roles, each including the one before:
  - **User:** works in the projects they have permissions for (below).
  - **ReleaseManager:** also **Complete** and **Reopen** releases (needs Update in the project too).
  - **Admin:** every right in every project; also manage users and roles, view the audit log, import.
- **Project permissions** (`ProjectPermissions`), set by an Admin per user in the user dialog: Create, Read, Update, Delete per project. Create, Update and Delete each include Read.
  - **Read:** see the project, its releases, databases, scripts, history and bundles; find it in search and MCP `find`.
  - **Create:** add releases, databases and scripts. **Update:** edit and reorder, restore revisions, complete/reopen. **Delete:** delete releases, databases, scripts and the project.
  - Without Read the project is invisible: left out of lists and search, and a direct request answers 404, so names aren't revealed. With Read but without the right needed the answer is 403 with a message that names the project.
  - Anyone may create a project; the creator gets every right in it. Project names stay unique across the whole app, so a name may be "taken" by a project the user can't see.
  - Checked in one place (`ProjectAccessServices`) that every content service calls, so the web app, the API and MCP follow the same rules. Responses for projects, releases and databases carry `access` (the caller's rights) so the UI and LLMs know what is allowed.
  - At upgrade (migration `AddProjectPermissions`) every existing user got every right in every existing project, so nobody lost access; Admins narrow it down afterwards.
- Policies are declared once (`Policies.CanManageReleases`, `Policies.Admin`) and applied to endpoint groups. MCP tools check the same policies.
- The UI hides buttons the user isn't allowed to use, but the API enforces the rule regardless.

### 8.4 Other
- **Local development:** a seeded `dev` admin account via user-secrets. Auth is never switched off, so the dev setup matches the test server.
- Login and `/auth/refresh` are rate-limited per IP (fixed window) to slow down password guessing.
- **HTTPS only:** the test server has an SSL certificate. The API enables `UseHttpsRedirection` and HSTS, and the refresh cookie is `Secure`. MCP clients connect with `https://…/mcp`.
- Secrets (connection string, JWT signing key, bootstrap admin password) are never in `appsettings*.json` or source control: IIS environment variables on the test server, user-secrets on dev machines. See §9.

## 9. Hosting and operations

- **Test server:** API published as a framework-dependent `net10.0` app (the Hosting Bundle provides the runtime; `web.config` starts it with `dotnet DbScriptManager.Api.dll`), hosted in **IIS** (ASP.NET Core Module V2, in-process hosting, own app pool with "No Managed Code"; HTTPS binding with the server's SSL certificate). Requires the ASP.NET Core 10 Hosting Bundle on the server. The built Angular app is served by the API from `wwwroot`, so there's one URL and no CORS.
- **Database:** a dedicated `DbScriptManager` database on **SQL Server** (`<server>\<instance>`, SQL Server 2019+). Dev machines use LocalDB. It is completely separate from the projects' own databases. The app connects with a dedicated **SQL login** (username + password) that has `db_datareader`/`db_datawriter` only. Migrations run with a separate SQL login that has `db_owner`.
- **Configuration on the test server:** secrets are set as **IIS environment variables** for the site (IIS Manager → site → Configuration Editor → `system.webServer/aspNetCore` → `environmentVariables`). Setting them at that level stores them in `applicationHost.config`, not in the deployed `web.config`, so they survive redeploys and aren't in the publish output. ASP.NET Core reads them through its normal configuration, using `__` as the section separator:

  | Variable | Value |
  |---|---|
  | `ASPNETCORE_ENVIRONMENT` | `Production` |
  | `ConnectionStrings__DefaultConnection` | `Server=<server>\<instance>;Database=DbScriptManager;User Id=<app login>;Password=<…>;Encrypt=True;TrustServerCertificate=<True unless SQL Server has a trusted cert>` |
  | `Auth__Jwt__SigningKey` | 32+ random bytes, base64 |
  | `Auth__Jwt__Issuer` / `Auth__Jwt__Audience` | e.g. `DbScriptManager` |
  | `Auth__BootstrapAdmin__UserName` / `Auth__BootstrapAdmin__Password` | used only on first start when there are no users; can be removed afterwards |

  On startup the API validates that the connection string and signing key are present (`ValidateOnStart`) and refuses to start with a clear log message if not.
- **Migrations on deploy:** `publish.ps1` generates an idempotent `migrate.sql`; `install.ps1` runs it with `sqlcmd -I` (filtered indexes need `QUOTED_IDENTIFIER ON`) as the `db_owner` deploy login, whose password is asked for at install time. The running app never has schema rights.
- **Backups:** the regular SQL Server backup on the test server.
- **Logging:** the built-in logger. On IIS, warnings and errors (including unhandled errors with their `errorId`) go to the Windows Event Log; `web.config` stdout logging can be switched on temporarily for start-up failures. A `/health` endpoint checks database connectivity.
- **Deploying a new version:** `deploypublish.ps1` (Angular build, tests, `dotnet publish` with `FolderProfile`, `migrate.sql`, zip) on a dev machine, then `deployinstall.ps1` on the server (`app_offline.htm`, migrate, mirror files, back online, `/health`). Step-by-step runbook, one-time IIS/SQL setup and troubleshooting: [DEPLOY.md](DEPLOY.md). CI/CD is optional.
- **Local dev:** `dotnet run` for the API (LocalDB by default) and `ng serve` with a proxy to the API. Docker isn't required.

## 10. Delivery phases

1. ✅ **Foundation:** solution skeleton, Domain + EF model + first migration, **users + JWT login/refresh + bootstrap admin**, CRUD for projects/releases/databases/scripts, reorder, bundle endpoint. Integration tests (including auth).
2. ✅ **Frontend parity:** Angular login page + interceptor + guard, then features matching today's app (navigation, drag reorder, viewer/editor, copy all, download, theme). Legacy JSON import.
3. ✅ **MCP:** API keys (`/account/api-keys` page + `X-Api-Key` auth handler), read, write and delete tools, `find` by name, script search and history. Round-trip tests with the official MCP client.
. ✅ **Project permissions:** per-user Create/Read/Update/Delete per project, edited in the user dialog; projects without Read are hidden everywhere (web, API, MCP).

## 11. Environment notes

- .NET SDK 10+ (including 11 with roll-forward) and ASP.NET Core 10.0 runtime.
- Node 24+ for the Angular frontend (`DbScriptManager.Frontend`).
- `sqlcmd` and SQL Server (e.g. `<server>\<instance>`) on the server; LocalDB for local development.
- Hosting target: IIS, HTTPS with an SSL certificate.

## 12. Decisions

| Topic | Decision |
|---|---|
| Hosting | IIS, HTTPS with SSL certificate |
| Database | `DbScriptManager` on SQL Server (`<server>\<instance>`), SQL login (username + password) |
| Secrets | IIS environment variables on the server; user-secrets on dev machines |
| App login | JWT (username + password accounts in the app) |
| MCP auth | Personal API keys (`X-Api-Key`) |
| Release completion | "Complete" / "Reopen" buttons, ReleaseManager or Admin only; not available via MCP |

No open questions remain for phase 1.
