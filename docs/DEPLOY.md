# Deploying DbScriptManager to IIS

One site in IIS serves the web app, the API (`/v1`), the MCP server (`/mcp`) and `/health`. The app's database is `DbScriptManager` on your SQL Server instance (e.g. `<server>\<instance>`). It is separate from every project database.

| What | Where |
|---|---|
| Build the package (dev machine) | `deploy\publish.ps1` → `artifacts\DbScriptManager-<yyyyMMdd-HHmm>.zip` |
| Install it (server) | `deploy\install.ps1` |
| One-time database + logins | `deploy\sql\create-database-and-logins.sql` |
| Secrets | IIS environment variables on the site (never in files) |

The zip contains `DbScriptManager\` (the site) and `migrate.sql` (idempotent: it only runs migrations the database doesn't have yet).

---

## 1. One-time setup

### 1.1 Server prerequisites
1. Install the **ASP.NET Core 10 Hosting Bundle** (dotnet.microsoft.com → .NET 10 → "Hosting Bundle"). It installs the .NET runtime and the ASP.NET Core Module V2. Run `iisreset` afterwards.
2. `sqlcmd` must be available on the machine that runs `install.ps1`. It comes with SQL Server and SSMS, or install it separately.
3. You need the server's SSL certificate in *Local Computer → Personal*.

### 1.2 Database and logins (once, as a SQL sysadmin)
```powershell
sqlcmd -S "<server>\<instance>" -E -i deploy\sql\create-database-and-logins.sql `
  -v AppLogin="dsm_app" AppPassword="<strong password 1>" DeployLogin="dsm_deploy" DeployPassword="<strong password 2>"
```
- **`dsm_app`**: used by the running site. It can read and write data only and can't change the schema.
- **`dsm_deploy`**: `db_owner` of this database only. Used only by `install.ps1` to apply migrations.
- The script is safe to run again; it never changes existing passwords.

Keep both passwords in the team's password manager.

### 1.3 IIS site
1. Create the folder, e.g. `D:\Sites\DbScriptManager`.
2. **Application pool** `DbScriptManager`:
   - .NET CLR version **No Managed Code**.
   - Pipeline **Integrated**.
   - Identity *ApplicationPoolIdentity*.
   - Optional, to avoid a cold start after idle time: Start mode *AlwaysRunning* and Idle time-out `0`.
3. **Site** `DbScriptManager`: physical path from step 1, the pool from step 2, an **https** binding with the server certificate (host name/port as agreed). An http binding isn't needed. If there is one, the app redirects to https.
   - **Authentication:** Anonymous **Enabled**, Windows and Basic **Disabled**. The app has its own sign-in. If Windows Authentication stays on (often inherited from the server defaults), IIS adds `Negotiate`/`NTLM` to the app's 401 responses and the browser shows a Windows sign-in box. In an elevated prompt:

     ```bat
     %windir%\system32\inetsrv\appcmd.exe set config "DbScriptManager" -section:system.webServer/security/authentication/windowsAuthentication /enabled:false /commit:apphost
     %windir%\system32\inetsrv\appcmd.exe set config "DbScriptManager" -section:system.webServer/security/authentication/anonymousAuthentication /enabled:true /commit:apphost
     ```
4. **Environment variables** for the site. They are stored in `applicationHost.config`, not in the site folder, so deploys don't overwrite them and they're never in the package. Run in an elevated prompt (`appcmd` is in `%windir%\system32\inetsrv`):

   ```bat
   set APPCMD=%windir%\system32\inetsrv\appcmd.exe
   set SITE=DbScriptManager
   %APPCMD% set config "%SITE%" -section:system.webServer/aspNetCore /+"environmentVariables.[name='ASPNETCORE_ENVIRONMENT',value='Production']" /commit:apphost
   %APPCMD% set config "%SITE%" -section:system.webServer/aspNetCore /+"environmentVariables.[name='ConnectionStrings__DefaultConnection',value='Server=<server>\<instance>;Database=DbScriptManager;User Id=dsm_app;Password=<password 1>;Encrypt=True;TrustServerCertificate=True']" /commit:apphost
   %APPCMD% set config "%SITE%" -section:system.webServer/aspNetCore /+"environmentVariables.[name='Auth__Jwt__SigningKey',value='<base64 of 32 random bytes>']" /commit:apphost
   %APPCMD% set config "%SITE%" -section:system.webServer/aspNetCore /+"environmentVariables.[name='Auth__BootstrapAdmin__UserName',value='admin']" /commit:apphost
   %APPCMD% set config "%SITE%" -section:system.webServer/aspNetCore /+"environmentVariables.[name='Auth__BootstrapAdmin__Password',value='<temporary password, 10+ chars>']" /commit:apphost
   ```
   - Generate the signing key with:

     ```powershell
     $b = New-Object byte[] 32; [Security.Cryptography.RandomNumberGenerator]::Create().GetBytes($b); [Convert]::ToBase64String($b)
     ```

   - Use `TrustServerCertificate=False` if SQL Server has a certificate the web server trusts.
   - To change a value later, remove it first with `/-"environmentVariables.[name='…']"`, then add it again. Or use IIS Manager → site → *Configuration Editor* → `system.webServer/aspNetCore` → `environmentVariables`, with *From:* `ApplicationHost.config <location path='DbScriptManager'>`.

   Optional settings (defaults in brackets):
   - `Auth__Tokens__AccessTokenMinutes` [30]
   - `Auth__Tokens__RefreshTokenDays` [7]
   - `Auth__LoginAttemptsPerMinute` [10]
   - `Mcp__AllowDestructiveTools` [true]

   The app refuses to start, with a clear message, if the connection string or the signing key is missing or too short.

### 1.4 First deploy and first sign-in
1. Deploy as in section 2.
2. Open `https://<server>/`.
3. Sign in as the bootstrap admin, then choose a new password.
4. Remove the two `Auth__BootstrapAdmin__*` variables. They are only used while the Users table is empty.
5. Create the team's accounts under *Users*, and under *Project access* pick the projects each person works in, with Create / Read / Update / Delete. Admins can work in every project. Anyone who creates a project gets full rights in it.

> **Upgrading from a version without project permissions:** the update gives every existing user full rights in every existing project, so nobody loses access. Afterwards an Admin narrows it down per user under *Users*.
6. To import the old browser app's data, use *Import old backup*.

---

## 2. Deploying a new version

**On a dev machine** (Node 24 + .NET SDK 10+):
```powershell
.\deploy\publish.ps1                                   # builds Angular, runs the tests, publishes, writes migrate.sql, zips
.\deploy\publish.ps1 -Destination \\<server>\Deploy    # same, and copies the zip to a share
```

**On the server** (elevated PowerShell, with the `deploy` folder and the zip):
```powershell
.\install.ps1 -Package .\DbScriptManager-<timestamp>.zip -SitePath D:\Sites\DbScriptManager `
    -SqlServer "<server>\<instance>" -DeployLogin dsm_deploy -HealthUrl https://<server>/health
```
`install.ps1`:
1. Puts `app_offline.htm` in the site folder. IIS stops the app and shows "being updated".
2. Runs `migrate.sql` with `dsm_deploy`. It asks for the password; nothing is stored.
3. Mirrors the new files into the site folder. `logs\` is kept and files no longer shipped are removed.
4. Removes `app_offline.htm` and waits for `/health` to report `Healthy`.

If the migration or the copy fails, the script stops and the site **stays offline**. Nothing runs against a half-migrated database. Fix the cause and run the same command again. Every step can safely be repeated.

Doing it by hand instead: create `app_offline.htm`, run `sqlcmd -S "<server>\<instance>" -d DbScriptManager -U dsm_deploy -I -b -i migrate.sql`, copy the `DbScriptManager` folder over the site, then delete `app_offline.htm`. **`-I` is required**: the unique indexes are filtered indexes, which need `QUOTED_IDENTIFIER ON`.

### Rolling back
Install the previous zip with `install.ps1`. Migrations so far only add tables, columns (with defaults) and indexes, so an older version runs fine on a newer schema. If a future migration ever removes or renames something, its release notes must say so.

---

## 3. Checks after a deploy
- `https://<server>/health` returns `Healthy`. It checks the database connection.
- Sign in and open a project.
- AI assistants: `claude mcp add --transport http dbscripts https://<server>/mcp --header "X-Api-Key: dsm_…"` (users create keys under *API keys* in the user menu).

## 4. Troubleshooting

| Symptom | Look at |
|---|---|
| **HTTP Error 500.30 / 500.31** (app failed to start) | *Event Viewer → Windows Logs → Application* (source *IIS AspNetCore Module V2* and *.NET Runtime*). Usually a missing or short `Auth__Jwt__SigningKey`, a missing connection string, or a missing Hosting Bundle. For more detail, set `stdoutLogEnabled="true"` in the site's `web.config`; output goes to `logs\stdout_*.log`. The next deploy resets it. |
| **The browser asks for a Windows username/password** | Windows Authentication is enabled on the site. Disable it and keep Anonymous enabled (section 1.3, step 3). |
| **HTTP Error 500.19** | The Hosting Bundle isn't installed, or IIS wasn't restarted after installing it. |
| **`/health` is Unhealthy** | Database connection: server name, `dsm_app` password, firewall, `Encrypt` / `TrustServerCertificate`. |
| **Errors with an `errorId` in the app** | Event Viewer → Application. Errors are logged there (Warning and above) with the same id. |
| **Everyone was signed out** | The signing key changed. Keep `Auth__Jwt__SigningKey` stable. |
| **MCP client gets 401** | The key is revoked or expired, or its user is deactivated. Create a new key on the *API keys* page. |
