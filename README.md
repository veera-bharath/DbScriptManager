# DbScriptManager

Organize, version, and bundle SQL deployment scripts per **Project → Release → Target Database** with execution ordering, revision history, audit logs, per-project permissions, and an integrated MCP server. It stores and bundles script text only—it never connects to your target databases.

Architecture notes: [docs/DESIGN.md](docs/DESIGN.md)

## Features

- **Structured script organization:** Manage scripts under **Project → Release → Target Database** with drag-and-drop ordering, moving scripts between databases, and exporting or copying a single ordered `.sql` bundle.
- **Release lifecycle:** Releases start as `Draft` and can be marked `Completed` (or reopened) by a `ReleaseManager` or `Admin`. Completed releases are frozen and reject all edits, reorders, restores, and deletes.
- **Revision history & diffs:** Every script content, name, or description change creates a revision with side-by-side diffing and one-click restore in `Draft` releases.
- **Audit log:** Tracks `Created`, `Updated`, and `Deleted` actions with actor and source attribution (`Ui`, `Api`, `Mcp`, `System`).
- **Role & per-project permissions:** JWT authentication with refresh tokens, roles (`User`, `ReleaseManager`, `Admin`), and per-user `Create` / `Read` / `Update` / `Delete` access per project.
- **MCP server for AI assistants:** Streamable HTTP MCP endpoint at `/mcp` authenticated via personal API keys (`X-Api-Key`), enforcing the same permissions, concurrency, and audit rules as the web app.

## Layout

```text
DbScriptManager.sln
DbScriptManager.SharedKernel/         request/response DTOs, ResponseModel, shared enums & limits
DbScriptManager.Domain/               entities, constants, domain exceptions
DbScriptManager.Application/          I…Services + …Services per feature, IUnitOfWork/IRepository, mapping
DbScriptManager.Infrastructure/       EF Core (ApplicationDBContext, UnitOfWork, migrations), JWT, API-key auth, password hashing
DbScriptManager.Mcp/                  MCP tools calling Application services
DbScriptManager.Api/                  Controllers/V1, Registrations/, AppExceptionHandler; hosts /mcp and serves Angular from wwwroot
DbScriptManager.Frontend/             Angular 22 + Angular Material + CodeMirror 6 app
DbScriptManager.Application.Tests/    unit tests (xUnit + Moq)
DbScriptManager.Api.IntegrationTests/ API & MCP integration tests against LocalDB
docs/                                 architecture & design documentation
```

## Running locally

### Prerequisites

- [.NET SDK 10+](https://dotnet.microsoft.com/download)
- SQL Server or SQL Server LocalDB
- [Node.js 24+](https://nodejs.org/)

### 1. Configure user secrets

Secrets are stored in your local user-secrets profile and never committed to source control:

```powershell
cd DbScriptManager.Api
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Server=(localdb)\MSSQLLocalDB;Database=DbScriptManager;Trusted_Connection=True;TrustServerCertificate=True"
dotnet user-secrets set "Auth:Jwt:SigningKey" "<base64 of 32+ random bytes>"
dotnet user-secrets set "Auth:BootstrapAdmin:UserName" "admin"
dotnet user-secrets set "Auth:BootstrapAdmin:Password" "<at least 10 characters>"
```

You can generate a 32-byte base64 signing key in PowerShell with:

```powershell
$b = New-Object byte[] 32; [Security.Cryptography.RandomNumberGenerator]::Create().GetBytes($b); [Convert]::ToBase64String($b)
```

### 2. Start the app

**Option A: Single process (API serves built Angular app)**

```powershell
cd DbScriptManager.Frontend
npm install
npm run build
cd ..
dotnet run --project DbScriptManager.Api --launch-profile https
```

Open `https://localhost:7180`.

**Option B: Frontend with live reload**

```powershell
# Terminal 1 (API)
dotnet run --project DbScriptManager.Api --launch-profile https

# Terminal 2 (Angular dev server, proxies /v1 to https://localhost:7180)
cd DbScriptManager.Frontend
npm install
npm start
```

Open `http://localhost:4200`.

- In `Development`, EF Core migrations run automatically on startup when `Database:MigrateOnStartup` is `true` (configured in `DbScriptManager.Api/appsettings.Development.json`).
- When the `Users` table is empty, the bootstrap admin account from `Auth:BootstrapAdmin` is created (`MustChangePassword` is enforced on first sign-in).
- **Swagger UI:** `https://localhost:7180/swagger` (`Development` only)
- **Health check:** `https://localhost:7180/health`

## AI assistants (MCP)

The API exposes a Streamable HTTP MCP server at `/mcp`.

1. Sign in to the web app, open the user menu → **API keys (AI assistants)** → **New key**, and copy the generated command (the key is shown only once).
2. Register the MCP server in your client, for example:

   ```powershell
   claude mcp add --transport http dbscripts https://localhost:7180/mcp --header "X-Api-Key: dsm_..."
   ```

3. Available tools:
   - **Browse & read:** `list_projects`, `list_releases`, `list_databases`, `list_scripts`, `get_script`, `find`, `search_scripts`, `get_bundle`, `get_script_history`, `get_script_revision`
   - **Create & edit:** `create_project`, `create_release`, `create_database`, `create_script`, `update_script`, `restore_script_revision`, `reorder_scripts`, `move_script`
   - **Delete** (can be disabled via `Mcp:AllowDestructiveTools=false`): `delete_script`, `delete_database`, `delete_release`

Completed releases are read-only, releases cannot be completed or reopened via MCP, and all MCP mutations are audited with source `Mcp`.

## Tests

```powershell
# .NET unit & integration tests (requires LocalDB for Api.IntegrationTests)
dotnet test DbScriptManager.sln

# Angular unit tests (Vitest)
cd DbScriptManager.Frontend
npx ng test --watch=false
```

## API

Every REST endpoint uses `POST /v1/<Controller>/<Action>` with a JSON body and returns a `ResponseModel` (`success`, `message`, `responseCode`, `output`, `errorId`, `errors`). Updates include `audit.version` (`RowVersion`) for optimistic concurrency and return `409 Conflict` when stale. Callers authenticate with a JWT (`Authorization: Bearer`) or a personal API key (`X-Api-Key`).

When API contracts change, regenerate the frontend's TypeScript types from Swagger while the API is running locally:

```powershell
cd DbScriptManager.Frontend
npm run api:fetch
npm run api:types
```

## Configuration

| Key | Purpose |
|---|---|
| `ConnectionStrings:DefaultConnection` | SQL Server / LocalDB connection string (required at startup) |
| `Auth:Jwt:SigningKey` | Base64-encoded key, ≥ 32 bytes (required at startup) |
| `Auth:Jwt:Issuer` / `Audience` | JWT issuer and audience (default `DbScriptManager`) |
| `Auth:Tokens:AccessTokenMinutes` / `RefreshTokenDays` | Token lifetimes (default `30` / `7`) |
| `Auth:BootstrapAdmin:UserName` / `Password` | Initial admin account seeded only while the `Users` table is empty |
| `Auth:LoginAttemptsPerMinute` | Per-IP rate limit on login and refresh endpoints (default `10`) |
| `Database:MigrateOnStartup` | Runs EF Core migrations on startup when `true` (`true` in `Development`, `false` in `appsettings.json`) |
| `Mcp:AllowDestructiveTools` | Enables/disables MCP delete tools (default `true`) |

For environment-variable configuration, replace `:` with `__` (for example, `ConnectionStrings__DefaultConnection`).

## Database migrations

```powershell
dotnet tool restore

# Add a migration after updating the EF Core model
dotnet ef migrations add <Name> --project DbScriptManager.Infrastructure --startup-project DbScriptManager.Api --output-dir Persistence/Migrations

# Generate an idempotent SQL migration script
dotnet ef migrations script --idempotent --project DbScriptManager.Infrastructure --startup-project DbScriptManager.Api -o migrate.sql
```
