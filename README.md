# DbScriptManager

Internal tool for organizing SQL scripts per **Project → Release → Database**, keeping them in execution order, and bundling them into one deployable `.sql` file. It only stores script text; it never connects to the projects' databases.

- Design: [docs/DESIGN.md](docs/DESIGN.md) · Deployment runbook: [docs/DEPLOY.md](docs/DEPLOY.md)
- Original browser-only app: [legacy/](legacy/)
- Clean Architecture layered solution (`Registrations/`, `I…Services`, `IUnitOfWork`, POST action routes with `ResponseModel`).

## Status

| Phase | Scope | State |
|---|---|---|
| 1 | Backend: data model, JWT login, CRUD, ordering, bundle, release Complete/Reopen, user admin | ✅ done |
| 2 | Angular frontend, legacy JSON import | ✅ done |
| 3 | MCP server + personal API keys | ✅ done |
| 4 | Script history (diff, restore), audit log, IIS publish/install scripts + runbook | ✅ done |
| 5 | Project permissions: per-user Create / Read / Update / Delete per project | ✅ done |

## Layout

```
DbScriptManager.sln
DbScriptManager.SharedKernel/         request/response models, ResponseModel, shared enums
DbScriptManager.Domain/               entities, constants, domain exceptions
DbScriptManager.Application/          I…Services + …Services per feature, IUnitOfWork/IRepository, mapping
DbScriptManager.Infrastructure/       EF Core (ApplicationDBContext, EFRepository, UnitOfWork, migrations), JWT, API-key auth, password hashing
DbScriptManager.Mcp/                  MCP tools for AI assistants (call the same Application services)
DbScriptManager.Api/                  Controllers/V1, Registrations/, AppExceptionHandler; hosts /mcp; serves the Angular build from wwwroot
DbScriptManager.Frontend/             Angular 22 app
DbScriptManager.Application.Tests/    service tests (xUnit + Moq)
DbScriptManager.Api.IntegrationTests/ API tests against a throwaway LocalDB database
deploy/                               publish.ps1 (package), install.ps1 (server), sql/ (one-time database + logins)
legacy/                               original HTML/JS app
```

## Running locally

Requirements: .NET SDK 10+, SQL Server / LocalDB, Node 24+.

One-time secrets (stored in your user profile, never in the repo):

```powershell
cd DbScriptManager.Api
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Server=(localdb)\MSSQLLocalDB;Database=DbScriptManager;Trusted_Connection=True;TrustServerCertificate=True"
dotnet user-secrets set "Auth:Jwt:SigningKey" "<base64 of 32+ random bytes>"
dotnet user-secrets set "Auth:BootstrapAdmin:UserName" "admin"
dotnet user-secrets set "Auth:BootstrapAdmin:Password" "<at least 10 characters>"
```

**Option A: one process (like the test server)**

```powershell
cd DbScriptManager.Frontend; npm install; npm run build; cd ..
dotnet run --project DbScriptManager.Api --launch-profile https
```

Open `https://localhost:7180`.

**Option B: frontend with live reload**

```powershell
dotnet run --project DbScriptManager.Api --launch-profile https     # terminal 1
cd DbScriptManager.Frontend; npm start                              # terminal 2
```

Open `http://localhost:4200`. `/v1` calls are proxied to the API.

- In Development the LocalDB database `DbScriptManager` is created and migrated on startup.
- On an empty database the bootstrap admin is created. Its password must be changed at first sign-in.
- Swagger UI: `https://localhost:7180/swagger` (Development only). Health: `/health`.

## AI assistants (MCP)

The API hosts an MCP server at `/mcp` (Streamable HTTP). An assistant such as Claude Code can then browse, search, add, edit and reorder scripts as you, under the same rules as the web app.

1. In the web app: user menu → **API keys (AI assistants)** → **New key**. Copy the command it shows (the key is shown only once).
2. Run it, e.g.

   ```powershell
   claude mcp add --transport http dbscripts https://<server>/mcp --header "X-Api-Key: dsm_..."
   ```

3. Ask things like *"In E-Commerce/Release 2.4.0/AuthDB, add a script that adds an Email column to Users, before the seed script"*.

Tools: `list_projects`, `list_releases`, `list_databases`, `list_scripts`, `get_script`, `find` (by names), `search_scripts`, `get_bundle`, `get_script_history`, `get_script_revision`, `create_project/release/database/script`, `update_script`, `restore_script_revision`, `reorder_scripts`, `move_script`, and (destructive, can be disabled with `Mcp:AllowDestructiveTools=false`) `delete_script/database/release`. Completed releases are read-only, and there's no tool to complete or reopen a release. Every change is recorded with your name and source `Mcp`.

## Tests

```powershell
dotnet test DbScriptManager.sln                                                  # 90 service + 39 API/MCP tests
cd DbScriptManager.Frontend; npx ng test --watch=false                           # Angular unit tests
```

## After changing the API

Regenerate the frontend's TypeScript types from Swagger (API running locally):

```powershell
cd DbScriptManager.Frontend; npm run api:fetch; npm run api:types
```

## Configuration

| Key | Purpose |
|---|---|
| `ConnectionStrings:DefaultConnection` | App database (SQL login with read/write only on the server) |
| `Auth:Jwt:SigningKey` | Base64, ≥ 32 bytes. Startup fails if missing or too short |
| `Auth:Jwt:Issuer` / `Audience` | Default `DbScriptManager` |
| `Auth:Tokens:AccessTokenMinutes` / `RefreshTokenDays` | Default 30 / 7 |
| `Auth:BootstrapAdmin:UserName` / `Password` | Only used while the Users table is empty |
| `Auth:LoginAttemptsPerMinute` | Per-IP limit on login/refresh, default 10 |
| `Database:MigrateOnStartup` | `true` only in Development |
| `Mcp:AllowDestructiveTools` | Default `true`; `false` removes the MCP delete tools |

On the IIS test server these are IIS environment variables (`__` instead of `:`, e.g. `ConnectionStrings__DefaultConnection`); see DESIGN.md §9.

## Database migrations

```powershell
dotnet tool restore
# add a migration after changing the model
dotnet ef migrations add <Name> --project DbScriptManager.Infrastructure --startup-project DbScriptManager.Api --output-dir Persistence/Migrations
# script for the test server (run with the db_owner login)
dotnet ef migrations script --idempotent --project DbScriptManager.Infrastructure --startup-project DbScriptManager.Api -o migrate.sql
```

## API

POST-action RPC style: every call is `POST /v1/<Controller>/<Action>` with a JSON body, and every reply is a `ResponseModel` (`success`, `message`, `responseCode`, `output`, `errorId`, `errors`). See Swagger or DESIGN.md §5 for the list. Updates send back the `audit.version` they last read; a stale version returns 409. Callers sign in with a JWT (`Authorization: Bearer`, from `Auth/Login`) or a personal API key (`X-Api-Key`). The web client sends `X-Client: web` so its changes are recorded with source `Ui`.

## Deploying to IIS

```powershell
.\deploy\publish.ps1     # dev machine: Angular build, tests, publish, idempotent migrate.sql → artifacts\DbScriptManager-<timestamp>.zip
.\install.ps1 -Package <zip> -SitePath D:\Sites\DbScriptManager -SqlServer "<server>\<instance>" -DeployLogin dsm_deploy -HealthUrl https://<server>/health   # on the server
```

One-time IIS and SQL setup, environment variables, rollback and troubleshooting: [docs/DEPLOY.md](docs/DEPLOY.md).
